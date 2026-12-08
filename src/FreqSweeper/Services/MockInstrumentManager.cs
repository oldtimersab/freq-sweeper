using System.Threading.Channels;
using FreqSweeper.Application;
using FreqSweeper.Models.Dtos;
using FreqSweeper.Models.Enums;

namespace FreqSweeper.Services;

public sealed class MockInstrumentManager(
    IHostApplicationLifetime applicationLifetime,
    ILogger<MockInstrumentManager> logger
) : IInstrumentManager, IAsyncDisposable
{
    const double MockMeasurementFailureProbability = 0.05;
    const double MockInstrumentOfflineProbability = 0.10;
    const double MockMeasurementStartProbability = 2.0 / 3.0;
    static readonly TimeSpan FailedStatusDuration = TimeSpan.FromSeconds(5);

    static readonly InstrumentDto[] MockInstrumentCatalog =
    [
        new()
        {
            Id = Guid.Parse("df25d619-86fd-4eca-82d2-8b62db3934f1"),
            Name = "RTB22 Lab Station 1",
            InstrumentType = InstrumentType.RTB2,
            UseTcp = true,
            Hostname = "192.168.1.1",
            Port = 5025
        },
        new()
        {
            Id = Guid.Parse("6139ef4f-676b-4c28-a7a8-0a7fe78e399e"),
            Name = "RTB22 Lab Station 2",
            InstrumentType = InstrumentType.RTB2,
            UseTcp = true,
            Hostname = "192.168.1.2",
            Port = 5025
        },
        new()
        {
            Id = Guid.Parse("8e1e2bcc-bc94-4c70-8b9b-a2f0dbfb599f"),
            Name = "RTB22 Lab Station 3",
            InstrumentType = InstrumentType.RTB2,
            UseTcp = true,
            Hostname = "192.168.1.3",
            Port = 5025
        },
        new()
        {
            Id = Guid.Parse("94005f0d-e28d-41c5-9482-0225d4cb53b8"),
            Name = "RTB22 Lab Station 4",
            InstrumentType = InstrumentType.RTB2,
            UseTcp = true,
            Hostname = "192.168.1.4",
            Port = 5025
        },
        new()
        {
            Id = Guid.Parse("e97dd6a7-6a5a-45e8-890f-44aa9e427cc8"),
            Name = "RTB22 Lab Station 5",
            InstrumentType = InstrumentType.RTB2,
            UseTcp = true,
            Hostname = "192.168.1.5",
            Port = 5025
        },
        new()
        {
            Id = Guid.Parse("24d90748-b22c-4a46-9016-04e661f3b92f"),
            Name = "RTB22 Lab Station 6",
            InstrumentType = InstrumentType.RTB2,
            UseTcp = true,
            Hostname = "192.168.1.6",
            Port = 5025
        }
    ];

    sealed record InstrumentStateSubscriber(
        AuthenticatedCircuit Connection,
        Channel<InstrumentStateUpdate> Channel
    );

    readonly object _gate = new();
    readonly Dictionary<Guid, InstrumentState> _instrumentStates = [];
    readonly Dictionary<Guid, InstrumentStateSubscriber> _instrumentStateSubscribers = [];
    readonly Dictionary<Guid, DateTime> _failedInstrumentRecoveryTimes = [];
    readonly Dictionary<Guid, Task> _measurementUpdateTasks = [];
    readonly CancellationTokenSource _instrumentUpdatesCancellation =
        CancellationTokenSource.CreateLinkedTokenSource(
            applicationLifetime.ApplicationStopping
        );
    List<UserDto> _mockUsers = [];
    Task _instrumentUpdateTask = Task.CompletedTask;
    long _instrumentStateSequenceNumber;
    bool _instrumentStatesInitialized;
    bool _disposed;

    public Task<InstrumentStateSubscription>
    SubscribeToInstrumentStateAsync(AuthenticatedCircuit connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(connection.User);
        ArgumentException.ThrowIfNullOrWhiteSpace(connection.CircuitId);

        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<InstrumentStateUpdate>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false }
        );

        int subscriberCount;
        InstrumentStateSnapshot snapshot;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            EnsureInstrumentStatesInitializedUnderLock(connection.User);
            _instrumentStateSubscribers.Add(
                subscriptionId,
                new InstrumentStateSubscriber(connection, channel)
            );
            subscriberCount = _instrumentStateSubscribers.Count;
            snapshot = new InstrumentStateSnapshot
            {
                SequenceNumber = _instrumentStateSequenceNumber,
                Instruments = _instrumentStates.Values
                    .OrderBy(state => state.Instrument.Name)
                    .ToArray()
            };
        }

        logger.LogInformation(
            "Instrument state subscription {SubscriptionId} opened for user {UserId} on circuit {CircuitId}.\nNew subscriber count: {SubscriberCount}",
            subscriptionId,
            connection.User.Id,
            connection.CircuitId,
            subscriberCount
        );

        return Task.FromResult(
            new InstrumentStateSubscription(
                snapshot,
                channel.Reader.ReadAllAsync(),
                () => UnsubscribeFromInstrumentState(subscriptionId)
            )
        );
    }

    void EnsureInstrumentStatesInitializedUnderLock(UserDto user)
    {
        if (!_mockUsers.Any(mockUser => mockUser.Id == user.Id))
        {
            _mockUsers.Add(user);
        }

        if (_instrumentStatesInitialized)
        {
            return;
        }

        foreach (var instrument in MockInstrumentCatalog)
        {
            _instrumentStates.Add(
                instrument.Id,
                CreateInitialInstrumentState(instrument)
            );
        }

        _instrumentStatesInitialized = true;
        foreach (var state in _instrumentStates.Values)
        {
            if (state.OngoingMeasurement is { } measurement)
            {
                StartMeasurementUpdateStreamUnderLock(
                    state.Instrument.Id,
                    measurement
                );
            }
        }

        _instrumentUpdateTask = GenerateMockInstrumentUpdatesAsync(
            _instrumentUpdatesCancellation.Token
        );
    }

    async Task GenerateMockInstrumentUpdatesAsync(CancellationToken ct)
    {
        var nextRandomUpdateAt = DateTime.UtcNow.AddSeconds(3);
        try
        {
            while (true)
            {
                DateTime? nextFailureRecoveryAt;
                lock (_gate)
                {
                    nextFailureRecoveryAt = _failedInstrumentRecoveryTimes.Count == 0
                        ? null
                        : _failedInstrumentRecoveryTimes.Values.Min();
                }

                var nextUpdateAt = nextFailureRecoveryAt is { } recoveryAt
                    ? DateTime.Compare(recoveryAt, nextRandomUpdateAt) < 0
                        ? recoveryAt
                        : nextRandomUpdateAt
                    : nextRandomUpdateAt;
                var delay = nextUpdateAt - DateTime.UtcNow;
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, ct);
                }

                var recoveredFailures = RestoreExpiredInstrumentFailures();
                if (DateTime.UtcNow >= nextRandomUpdateAt)
                {
                    nextRandomUpdateAt = DateTime.UtcNow.AddSeconds(3);
                    if (!recoveredFailures)
                    {
                        PublishRandomInstrumentStateUpdate();
                    }
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
    }

    bool RestoreExpiredInstrumentFailures()
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            var expiredInstrumentIds = _failedInstrumentRecoveryTimes
                .Where(entry => entry.Value <= now)
                .Select(entry => entry.Key)
                .ToArray();

            foreach (var instrumentId in expiredInstrumentIds)
            {
                _failedInstrumentRecoveryTimes.Remove(instrumentId);
                if (_instrumentStates.TryGetValue(instrumentId, out var state)
                    && state.Status == InstrumentStatus.Failed)
                {
                    PublishInstrumentStateUpdateUnderLock(
                        instrumentId,
                        state with { Status = InstrumentStatus.Online }
                    );
                }
            }

            return expiredInstrumentIds.Length > 0;
        }
    }

    void StartMeasurementUpdateStreamUnderLock(
        Guid instrumentId,
        OngoingMeasurementState measurement
    )
    {
        var startSignal = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _measurementUpdateTasks.Add(
            measurement.MeasurementId,
            GenerateMeasurementUpdatesAsync(
                instrumentId,
                measurement.MeasurementId,
                startSignal.Task,
                _instrumentUpdatesCancellation.Token
            )
        );
        startSignal.SetResult();
    }

    async Task GenerateMeasurementUpdatesAsync(
        Guid instrumentId,
        Guid measurementId,
        Task startSignal,
        CancellationToken ct
    )
    {
        await startSignal;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                if (!PublishMeasurementUpdate(instrumentId, measurementId))
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        finally
        {
            lock (_gate)
            {
                _measurementUpdateTasks.Remove(measurementId);
            }
        }
    }

    bool PublishMeasurementUpdate(Guid instrumentId, Guid measurementId)
    {
        lock (_gate)
        {
            if (_disposed
                || !_instrumentStates.TryGetValue(instrumentId, out var currentState)
                || currentState.OngoingMeasurement is not { } measurement
                || measurement.MeasurementId != measurementId)
            {
                return false;
            }

            if (Random.Shared.NextDouble() < MockMeasurementFailureProbability)
            {
                _failedInstrumentRecoveryTimes[instrumentId] =
                    DateTime.UtcNow + FailedStatusDuration;
                PublishInstrumentStateUpdateUnderLock(
                    instrumentId,
                    currentState with
                    {
                        Status = InstrumentStatus.Failed,
                        OngoingMeasurement = null
                    }
                );
                return false;
            }

            var progress = Math.Min(
                100,
                measurement.ProgressPercentage + Random.Shared.Next(1, 8)
            );
            var nextState = progress == 100
                ? currentState with
                {
                    Status = InstrumentStatus.Online,
                    OngoingMeasurement = null
                }
                : currentState with
                {
                    OngoingMeasurement = measurement with
                    {
                        ProgressPercentage = progress
                    }
                };

            PublishInstrumentStateUpdateUnderLock(instrumentId, nextState);
            return progress < 100;
        }
    }

    void PublishRandomInstrumentStateUpdate()
    {
        lock (_gate)
        {
            if (_disposed || _instrumentStates.Count == 0)
            {
                return;
            }

            var instrumentId = _instrumentStates.Keys.ElementAt(
                Random.Shared.Next(_instrumentStates.Count)
            );
            var currentState = _instrumentStates[instrumentId];
            if (currentState.Status == InstrumentStatus.Failed
                || currentState.OngoingMeasurement is not null)
            {
                return;
            }

            var nextState = CreateNextInstrumentState(currentState);
            if (nextState == currentState)
            {
                return;
            }

            PublishInstrumentStateUpdateUnderLock(instrumentId, nextState);
            if (nextState.OngoingMeasurement is { } measurement)
            {
                StartMeasurementUpdateStreamUnderLock(instrumentId, measurement);
            }
        }
    }

    void PublishInstrumentStateUpdateUnderLock(
        Guid instrumentId,
        InstrumentState state
    )
    {
        _instrumentStates[instrumentId] = state;
        var update = new InstrumentUpserted
        {
            SequenceNumber = ++_instrumentStateSequenceNumber,
            State = state
        };

        foreach (var subscriber in _instrumentStateSubscribers.Values)
        {
            subscriber.Channel.Writer.TryWrite(update);
        }
    }

    InstrumentState CreateInitialInstrumentState(InstrumentDto instrument)
    {
        var status = Random.Shared.Next(3) switch
        {
            0 => InstrumentStatus.Offline,
            1 => InstrumentStatus.Online,
            _ => InstrumentStatus.InUse
        };

        var ongoingMeasurement =
            status == InstrumentStatus.InUse && _mockUsers.Count > 0
                ? CreateMockOngoingMeasurement()
                : null;

        if (status == InstrumentStatus.InUse && ongoingMeasurement is null)
        {
            status = InstrumentStatus.Online;
        }

        return new InstrumentState
        {
            Instrument = instrument,
            Status = status,
            OngoingMeasurement = ongoingMeasurement
        };
    }

    InstrumentState CreateNextInstrumentState(InstrumentState currentState)
    {
        if (currentState.Status == InstrumentStatus.Failed)
        {
            return currentState;
        }

        var status = currentState.Status == InstrumentStatus.Online
            ? SelectNextOnlineInstrumentStatus()
            : Random.Shared.Next(2) switch
            {
                0 => InstrumentStatus.Offline,
                _ => InstrumentStatus.Online
            };
        var measurement =
            status == InstrumentStatus.InUse && _mockUsers.Count > 0
                ? CreateMockOngoingMeasurement()
                : null;

        if (status == InstrumentStatus.InUse && measurement is null)
        {
            status = InstrumentStatus.Online;
        }

        return currentState with
        {
            Status = status,
            OngoingMeasurement = measurement
        };
    }

    static InstrumentStatus SelectNextOnlineInstrumentStatus()
    {
        var choice = Random.Shared.NextDouble();
        if (choice < MockInstrumentOfflineProbability)
        {
            return InstrumentStatus.Offline;
        }

        return choice
            < MockInstrumentOfflineProbability + MockMeasurementStartProbability
                ? InstrumentStatus.InUse
                : InstrumentStatus.Online;
    }

    OngoingMeasurementState CreateMockOngoingMeasurement()
    {
        var user = _mockUsers[Random.Shared.Next(_mockUsers.Count)];
        return new OngoingMeasurementState
        {
            MeasurementId = Guid.NewGuid(),
            Kind = MeasurementKind.FrequencySweep,
            UserId = user.Id,
            UserName = user.Name,
            ProgressPercentage = 0
        };
    }

    ValueTask UnsubscribeFromInstrumentState(Guid subscriptionId)
    {
        lock (_gate)
        {
            if (_instrumentStateSubscribers.Remove(
                subscriptionId,
                out var subscriber
            ))
            {
                subscriber.Channel.Writer.TryComplete();
                logger.LogInformation(
                    "Instrument state subscription {SubscriptionId} for user {UserId} on circuit {CircuitId} closed.\nNew subscriber count: {SubscriberCount}",
                    subscriptionId,
                    subscriber.Connection.User.Id,
                    subscriber.Connection.CircuitId,
                    _instrumentStateSubscribers.Count
                );
            }
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        Task instrumentUpdateTask;
        Task[] measurementUpdateTasks;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            foreach (var subscriber in _instrumentStateSubscribers.Values)
            {
                subscriber.Channel.Writer.TryComplete();
            }

            _instrumentStateSubscribers.Clear();
            instrumentUpdateTask = _instrumentUpdateTask;
            measurementUpdateTasks = _measurementUpdateTasks.Values.ToArray();
        }

        _instrumentUpdatesCancellation.Cancel();

        try
        {
            await Task.WhenAll(
                measurementUpdateTasks.Append(instrumentUpdateTask)
            );
        }
        finally
        {
            _instrumentUpdatesCancellation.Dispose();
        }
    }
}