using System.Runtime.CompilerServices;
using System.Threading.Channels;
using FreqSweeper.Application;
using FreqSweeper.Data;
using FreqSweeper.Models.Dtos;
using FreqSweeper.Models.Entities;
using FreqSweeper.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Services;

public sealed class SessionManager(
    IDbContextFactory<ApplicationDbContext> dbContextFactory,
    IHostApplicationLifetime applicationLifetime,
    ILogger<SessionManager> logger
) : IAsyncDisposable
{
    readonly object _gate = new();
    readonly Dictionary<Guid, ActiveMeasurementRun> _activeRuns = [];
    readonly Dictionary<Guid, Guid> _instrumentRunIds = [];
    readonly Dictionary<Guid, ListSubscriber> _listSubscribers = [];
    bool _disposed;

    public async Task<InstrumentStateSubscription>
    SubscribeToInstrumentStateAsync(AuthenticatedCircuit connection)
    {
        throw new NotImplementedException();
    }

    public async Task<Guid> StartMeasurementAsync(
        Guid userId,
        Guid instrumentId,
        IMeasurementOperation operation,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ct.ThrowIfCancellationRequested();

        User user;
        Instrument instrument;
        await using (var db = await dbContextFactory.CreateDbContextAsync(ct))
        {
            user = await db.Users.AsNoTracking()
                .SingleOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new KeyNotFoundException(
                    $"User '{userId}' does not exist."
                );

            instrument = await db.Instruments.AsNoTracking()
                .SingleOrDefaultAsync(i => i.Id == instrumentId, ct)
                ?? throw new KeyNotFoundException(
                    $"Instrument '{instrumentId}' does not exist."
                );
        }

        var startedAtUtc = DateTime.UtcNow;
        var measurementName =
            $"{operation.Kind} - {startedAtUtc:yyyy-MM-dd HH:mm:ss} UTC";
        var run = new ActiveMeasurementRun(
            Guid.NewGuid(),
            userId,
            user.UserName,
            instrumentId,
            instrument.Name,
            operation.Kind,
            measurementName,
            startedAtUtc,
            applicationLifetime.ApplicationStopping
        );

        lock (_gate)
        {
            if (_disposed)
            {
                run.CompleteSubscriptions();
                run.Dispose();
                throw new ObjectDisposedException(nameof(SessionManager));
            }

            if (_instrumentRunIds.ContainsKey(instrumentId))
            {
                run.CompleteSubscriptions();
                run.Dispose();
                throw new InvalidOperationException(
                    $"Instrument '{instrument.Name}' already has an active measurement."
                );
            }

            _activeRuns.Add(run.Id, run);
            _instrumentRunIds.Add(instrumentId, run.Id);
            PublishListItemUnderLock(run);
        }

        var executionTask = ExecuteAndPersistAsync(run, instrument, operation);
        run.SetExecutionTask(executionTask);
        return run.Id;
    }

    public async Task<bool> CancelMeasurementAsync(
        Guid requestingUserId,
        Guid measurementId,
        CancellationToken ct = default
    )
    {
        ActiveMeasurementRun? run;
        lock (_gate)
        {
            _activeRuns.TryGetValue(measurementId, out run);
        }

        if (run is null)
        {
            return false;
        }

        var isAdmin = await GetIsAdminAsync(requestingUserId, ct);
        if (!isAdmin && run.UserId != requestingUserId)
        {
            throw new UnauthorizedAccessException(
                "Only the owner or an admin can cancel this measurement."
            );
        }

        if (!run.RequestCancellation())
        {
            return false;
        }

        await run.WaitForExecutionAsync(ct);
        return true;
    }

    public async Task<List<MeasurementListItem>> GetActiveMeasurementListAsync(
        Guid userId,
        CancellationToken ct = default
    )
    {
        var isAdmin = await GetIsAdminAsync(userId, ct);
        var nowUtc = DateTime.UtcNow;

        lock (_gate)
        {
            return _activeRuns.Values
                .Where(run => isAdmin || run.UserId == userId)
                .Select(run => run.ToListItem(nowUtc))
                .OrderByDescending(item => item.StartedAt)
                .ToList();
        }
    }

    public async IAsyncEnumerable<MeasurementListUpdate>
        SubscribeToMeasurementListUpdatesAsync(
            Guid userId,
            [EnumeratorCancellation] CancellationToken ct = default
        )
    {
        var isAdmin = await GetIsAdminAsync(userId, ct);
        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<MeasurementListUpdate>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false }
        );

        lock (_gate)
        {
            _listSubscribers.Add(
                subscriptionId,
                new ListSubscriber(userId, isAdmin, channel)
            );

            var nowUtc = DateTime.UtcNow;
            foreach (var run in _activeRuns.Values)
            {
                if (isAdmin || run.UserId == userId)
                {
                    channel.Writer.TryWrite(
                        new MeasurementListItemUpserted(run.ToListItem(nowUtc))
                    );
                }
            }
        }

        try
        {
            await foreach (var update in channel.Reader.ReadAllAsync(ct))
            {
                yield return update;
            }
        }
        finally
        {
            lock (_gate)
            {
                _listSubscribers.Remove(subscriptionId);
                channel.Writer.TryComplete();
            }
        }
    }

    public async IAsyncEnumerable<MeasurementRunUpdate>
        SubscribeToMeasurementUpdatesAsync(
            Guid measurementId,
            Guid userId,
            [EnumeratorCancellation] CancellationToken ct = default
        )
    {
        var isAdmin = await GetIsAdminAsync(userId, ct);

        ActiveMeasurementRun? run;
        lock (_gate)
        {
            _activeRuns.TryGetValue(measurementId, out run);
        }

        if (run is null)
        {
            yield break;
        }

        if (!isAdmin && run.UserId != userId)
        {
            throw new UnauthorizedAccessException(
                "Only the owner or an admin can view this measurement."
            );
        }

        var subscription = run.Subscribe();
        try
        {
            await foreach (var update in subscription.Reader.ReadAllAsync(ct))
            {
                yield return update;
            }
        }
        finally
        {
            run.Unsubscribe(subscription.Id);
        }
    }

    public async ValueTask DisposeAsync()
    {
        ActiveMeasurementRun[] runs;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            runs = [.. _activeRuns.Values];
            foreach (var subscriber in _listSubscribers.Values)
            {
                subscriber.Channel.Writer.TryComplete();
            }

            _listSubscribers.Clear();
        }

        foreach (var run in runs)
        {
            run.RequestCancellation();
        }

        await Task.WhenAll(
            runs.Select(run => run.WaitForExecutionAsync(CancellationToken.None))
        );
    }

    async Task ExecuteAndPersistAsync(
        ActiveMeasurementRun run,
        Instrument instrument,
        IMeasurementOperation operation
    )
    {
        try
        {
            var context = new MeasurementExecutionContext(
                run.Id,
                run.UserId,
                run.UserName,
                run.MeasurementName,
                run.StartedAtUtc,
                instrument,
                percentage => ReportProgress(run, percentage),
                run.PublishData
            );

            var measurement = await operation.ExecuteAsync(
                context,
                run.CancellationToken
            );
            ArgumentNullException.ThrowIfNull(measurement);
            run.CancellationToken.ThrowIfCancellationRequested();

            if (!run.TryBeginCommit())
            {
                if (run.IsCancellationRequested)
                {
                    throw new OperationCanceledException(run.CancellationToken);
                }

                throw new InvalidOperationException(
                    "The measurement could not enter its commit phase."
                );
            }

            var completedAtUtc = DateTime.UtcNow;
            measurement.Id = run.Id;
            measurement.Name = run.MeasurementName;
            measurement.UserId = run.UserId;
            measurement.InstrumentId = run.InstrumentId;
            measurement.StartedAt = run.StartedAtUtc;
            measurement.CompletedAt = completedAtUtc;
            measurement.User = null!;
            measurement.Instrument = null!;

            await using (var db = await dbContextFactory.CreateDbContextAsync())
            {
                db.Measurements.Add(measurement);
                await db.SaveChangesAsync();
            }

            run.MarkCompleted(completedAtUtc);
            PublishListItem(run);
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested)
        {
            run.MarkCancelled();
            PublishListItemRemoved(run);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Automated measurement {MeasurementId} failed.",
                run.Id
            );
            run.MarkFailed();
            PublishListItemRemoved(run);
        }
        finally
        {
            run.CompleteSubscriptions();

            lock (_gate)
            {
                _activeRuns.Remove(run.Id);
                if (_instrumentRunIds.TryGetValue(
                    run.InstrumentId,
                    out var activeRunId
                ) && activeRunId == run.Id)
                {
                    _instrumentRunIds.Remove(run.InstrumentId);
                }
            }

            run.Dispose();
        }
    }

    async Task<bool> GetIsAdminAsync(Guid userId, CancellationToken ct)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(ct);
        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.IsAdmin })
            .SingleOrDefaultAsync(ct);

        return user?.IsAdmin
            ?? throw new KeyNotFoundException($"User '{userId}' does not exist.");
    }

    void ReportProgress(ActiveMeasurementRun run, int percentage)
    {
        run.ReportProgress(percentage);
        PublishListItem(run);
    }

    void PublishListItem(ActiveMeasurementRun run)
    {
        lock (_gate)
        {
            PublishListItemUnderLock(run);
        }
    }

    void PublishListItemUnderLock(ActiveMeasurementRun run)
    {
        if (!_activeRuns.ContainsKey(run.Id))
        {
            return;
        }

        var update = new MeasurementListItemUpserted(
            run.ToListItem(DateTime.UtcNow)
        );

        foreach (var subscriber in _listSubscribers.Values)
        {
            if (subscriber.IsAdmin || subscriber.UserId == run.UserId)
            {
                subscriber.Channel.Writer.TryWrite(update);
            }
        }
    }

    void PublishListItemRemoved(ActiveMeasurementRun run)
    {
        lock (_gate)
        {
            var update = new MeasurementListItemRemoved(run.Id);
            foreach (var subscriber in _listSubscribers.Values)
            {
                if (subscriber.IsAdmin || subscriber.UserId == run.UserId)
                {
                    subscriber.Channel.Writer.TryWrite(update);
                }
            }
        }
    }

    sealed record ListSubscriber(
        Guid UserId,
        bool IsAdmin,
        Channel<MeasurementListUpdate> Channel
    );
}
