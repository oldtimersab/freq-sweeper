using System.Threading.Channels;
using FreqSweeper.Models.Dtos;
using FreqSweeper.Models.Enums;

namespace FreqSweeper.Services;

/// <summary>
/// Keeps the in-memory lifecycle state and update stream for one measurement run.
/// </summary>
/// <remarks>
/// The gate protects state shared by the runner, cancellation requests, and
/// subscribers. New subscribers receive the run's update history before live
/// updates.
/// </remarks>
internal sealed class ActiveMeasurementRun : IDisposable
{
    readonly object _gate = new();
    readonly CancellationTokenSource _cancellationTokenSource;
    // Waiters must not observe the placeholder task before the runner is assigned.
    readonly TaskCompletionSource _executionTaskAssigned =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    // Retained so subscribers joining after a run starts can catch up.
    readonly List<MeasurementRunUpdate> _history = [];
    readonly Dictionary<Guid, Channel<MeasurementRunUpdate>> _subscribers = [];

    Task _executionTask = Task.CompletedTask;
    int _progressPercentage;
    MeasurementStatus _status = MeasurementStatus.Running;
    DateTime? _completedAtUtc;
    // Once persistence starts, cancellation could leave the saved result ambiguous.
    bool _committing;
    bool _cancellationRequested;
    bool _closed;
    bool _disposed;

    public ActiveMeasurementRun(
        Guid id,
        Guid userId,
        string? userName,
        Guid instrumentId,
        string instrumentName,
        MeasurementKind kind,
        string measurementName,
        DateTime startedAtUtc,
        CancellationToken applicationStopping
    )
    {
        Id = id;
        UserId = userId;
        UserName = userName;
        InstrumentId = instrumentId;
        InstrumentName = instrumentName;
        Kind = kind;
        MeasurementName = measurementName;
        StartedAtUtc = startedAtUtc;
        _cancellationTokenSource =
            CancellationTokenSource.CreateLinkedTokenSource(applicationStopping);
        _history.Add(new MeasurementStatusUpdate(MeasurementStatus.Running));
        _history.Add(new MeasurementProgressUpdate(0));
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public string? UserName { get; }

    public Guid InstrumentId { get; }

    public string InstrumentName { get; }

    public MeasurementKind Kind { get; }

    public string MeasurementName { get; }

    public DateTime StartedAtUtc { get; }

    public CancellationToken CancellationToken => _cancellationTokenSource.Token;

    public bool IsCancellationRequested
    {
        get
        {
            lock (_gate)
            {
                return _cancellationRequested
                    || _cancellationTokenSource.IsCancellationRequested;
            }
        }
    }

    public void SetExecutionTask(Task executionTask)
    {
        lock (_gate)
        {
            _executionTask = executionTask;
        }

        _executionTaskAssigned.TrySetResult();
    }

    public async Task WaitForExecutionAsync(CancellationToken cancellationToken)
    {
        await _executionTaskAssigned.Task.WaitAsync(cancellationToken);

        Task executionTask;
        lock (_gate)
        {
            executionTask = _executionTask;
        }

        await executionTask.WaitAsync(cancellationToken);
    }

    public MeasurementListItemDto ToListItem(DateTime nowUtc)
    {
        lock (_gate)
        {
            return new MeasurementListItemDto
            {
                Id = Id,
                MeasurementName = MeasurementName,
                Kind = Kind,
                StartedAt = StartedAtUtc,
                Duration = (_completedAtUtc ?? nowUtc) - StartedAtUtc,
                InstrumentName = InstrumentName,
                UserName = UserName,
                Status = _status,
                ProgressPercentage = _progressPercentage
            };
        }
    }

    public void ReportProgress(int percentage)
    {
        lock (_gate)
        {
            if (_closed || _status != MeasurementStatus.Running || _committing)
            {
                return;
            }

            if (percentage < _progressPercentage)
            {
                throw new InvalidOperationException(
                    "Measurement progress cannot move backwards."
                );
            }

            if (percentage == _progressPercentage)
            {
                return;
            }

            _progressPercentage = percentage;
            PublishUnderLock(new MeasurementProgressUpdate(percentage));
        }
    }

    public void PublishData(MeasurementRunUpdate update)
    {
        lock (_gate)
        {
            if (_closed || _status != MeasurementStatus.Running || _committing)
            {
                return;
            }

            PublishUnderLock(update);
        }
    }

    public bool TryBeginCommit()
    {
        lock (_gate)
        {
            if (_closed
                || _status != MeasurementStatus.Running
                || _cancellationRequested
                || _cancellationTokenSource.IsCancellationRequested)
            {
                return false;
            }

            _committing = true;
            return true;
        }
    }

    public bool RequestCancellation()
    {
        CancellationTokenSource cancellationTokenSource;
        lock (_gate)
        {
            if (_closed || _committing || _status != MeasurementStatus.Running)
            {
                return false;
            }

            _cancellationRequested = true;
            cancellationTokenSource = _cancellationTokenSource;
        }

        try
        {
            // Cancel outside the lock because callbacks may run synchronously.
            cancellationTokenSource.Cancel();
        }
        catch (ObjectDisposedException)
        {
            return false;
        }

        return true;
    }

    public void MarkCompleted(DateTime completedAtUtc)
    {
        lock (_gate)
        {
            _completedAtUtc = completedAtUtc;
            _progressPercentage = 100;
            _status = MeasurementStatus.Completed;
            PublishUnderLock(new MeasurementProgressUpdate(100));
            PublishUnderLock(new MeasurementStatusUpdate(MeasurementStatus.Completed));
        }
    }

    public void MarkCancelled()
    {
        SetTerminalStatus(MeasurementStatus.Cancelled);
    }

    public void MarkFailed()
    {
        SetTerminalStatus(MeasurementStatus.Failed);
    }

    public (Guid Id, ChannelReader<MeasurementRunUpdate> Reader) Subscribe()
    {
        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<MeasurementRunUpdate>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false }
        );

        lock (_gate)
        {
            foreach (var update in _history)
            {
                channel.Writer.TryWrite(update);
            }

            if (_closed)
            {
                channel.Writer.TryComplete();
            }
            else
            {
                _subscribers.Add(subscriptionId, channel);
            }
        }

        return (subscriptionId, channel.Reader);
    }

    public void Unsubscribe(Guid subscriptionId)
    {
        lock (_gate)
        {
            if (_subscribers.Remove(subscriptionId, out var channel))
            {
                channel.Writer.TryComplete();
            }
        }
    }

    public void CompleteSubscriptions()
    {
        lock (_gate)
        {
            _closed = true;
            foreach (var channel in _subscribers.Values)
            {
                channel.Writer.TryComplete();
            }

            _subscribers.Clear();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _cancellationTokenSource.Dispose();
        }
    }

    void SetTerminalStatus(MeasurementStatus status)
    {
        lock (_gate)
        {
            if (_closed || _status != MeasurementStatus.Running)
            {
                return;
            }

            _completedAtUtc = DateTime.UtcNow;
            _status = status;
            PublishUnderLock(new MeasurementStatusUpdate(status));
        }
    }

    void PublishUnderLock(MeasurementRunUpdate update)
    {
        _history.Add(update);
        foreach (var channel in _subscribers.Values)
        {
            channel.Writer.TryWrite(update);
        }
    }
}
