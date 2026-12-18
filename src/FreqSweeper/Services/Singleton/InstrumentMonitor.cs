using Microsoft.EntityFrameworkCore;
using FreqSweeper.Models.Exceptions;
using FreqSweeper.Services.Transient;

namespace FreqSweeper.Services.Singleton;

/// <summary>
/// Periodically checks instruments discovered through the shared instrument
/// state subscription and stores the identity information they report.
/// </summary>
sealed class InstrumentMonitor : BackgroundService
{
    /// <summary>
    /// The delay between successive communication checks for each instrument.
    /// </summary>
    static readonly TimeSpan s_checkInterval = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Protects the collections that track active and completed monitoring tasks.
    /// </summary>
    readonly Lock _gate = new();

    /// <summary>
    /// The current monitoring task for each instrument being monitored.
    /// </summary>
    readonly Dictionary<Guid, MonitoringTask> _monitoringTasks = [];

    /// <summary>
    /// All active or not-yet-pruned monitoring tasks, including tasks removed
    /// from <see cref="_monitoringTasks"/> after an instrument disappears.
    /// </summary>
    readonly HashSet<MonitoringTask> _allTasks = [];

    /// <summary>
    /// Shared in-memory instrument state and update subscription source.
    /// </summary>
    readonly InstrumentStateStore _stateStore;

    /// <summary>
    /// Factory used to create short-lived contexts for updating instrument
    /// identity information.
    /// </summary>
    readonly IDbContextFactory<ApplicationDbContext> _dbContextFactory;

    /// <summary>
    /// Creates protocol-specific instrument sessions.
    /// </summary>
    readonly IInstrumentSessionFactory _sessionFactory;

    /// <summary>
    /// Logger for monitor lifecycle, communication failures, and unexpected
    /// errors.
    /// </summary>
    readonly ILogger<InstrumentMonitor> _logger;

    /// <summary>
    /// Creates the hosted monitor and its required state, persistence, and
    /// session dependencies.
    /// </summary>
    /// <param name="stateStore">The source of instrument snapshots and updates.</param>
    /// <param name="dbContextFactory">
    /// Creates database contexts for persisting instrument identity details.
    /// </param>
    /// <param name="sessionFactory">
    /// Opens instrument sessions without exposing their communication protocol.
    /// </param>
    /// <param name="logger">The logger used by this monitor.</param>
    public InstrumentMonitor(
        InstrumentStateStore stateStore,
        IDbContextFactory<ApplicationDbContext> dbContextFactory,
        IInstrumentSessionFactory sessionFactory,
        ILogger<InstrumentMonitor> logger
    )
    {
        _stateStore = stateStore;
        _dbContextFactory = dbContextFactory;
        _sessionFactory = sessionFactory;
        _logger = logger;
    }

    /// <summary>
    /// Subscribes to instrument state, starts monitoring tasks for the initial
    /// snapshot, and applies later additions, configuration changes, and
    /// deletions.
    /// </summary>
    /// <param name="stoppingToken">
    /// Cancels the subscription and all instrument monitoring tasks when the
    /// host shuts down.
    /// </param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var subscription = _stateStore.Subscribe();
        try
        {
            foreach (var state in subscription.Snapshot.Items)
            {
                await StartOrUpdateMonitoringTaskAsync(
                    state.Instrument,
                    stoppingToken
                );
            }

            await foreach (
                var update in subscription.Updates.WithCancellation(stoppingToken)
            )
            {
                switch (update)
                {
                    case InstrumentUpserted upserted:
                        await StartOrUpdateMonitoringTaskAsync(
                            upserted.State.Instrument,
                            stoppingToken
                        );
                        break;
                    case InstrumentDeleted deleted:
                        await StopMonitoringTaskAsync(deleted.InstrumentId);
                        break;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            await StopAllMonitoringTasksAsync();
        }
    }

    /// <summary>
    /// Starts monitoring a newly observed instrument or replaces its task when
    /// its configuration has changed. Runtime-only state updates do not restart
    /// the task.
    /// </summary>
    /// <param name="instrument">The latest instrument configuration.</param>
    /// <param name="stoppingToken">Cancels task creation during host shutdown.</param>
    async Task StartOrUpdateMonitoringTaskAsync(
        InstrumentDto instrument,
        CancellationToken stoppingToken
    )
    {
        MonitoringTask? previousTask = null;
        lock (_gate)
        {
            PruneCompletedTasksUnderLock();

            if (_monitoringTasks.TryGetValue(instrument.Id, out var existingTask))
            {
                if (existingTask.Instrument == instrument
                    && !existingTask.Completion.IsCompleted)
                {
                    return;
                }

                _monitoringTasks.Remove(instrument.Id);
                previousTask = existingTask;
            }
        }

        if (previousTask is not null)
        {
            previousTask.Cancellation.Cancel();
            await previousTask.Completion;
            previousTask.Dispose();
            lock (_gate)
            {
                _allTasks.Remove(previousTask);
            }
        }

        stoppingToken.ThrowIfCancellationRequested();

        var monitoringTask = new MonitoringTask(
            instrument,
            CancellationTokenSource.CreateLinkedTokenSource(stoppingToken)
        );
        var startSignal = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        monitoringTask.Completion = RunMonitoringTaskAsync(
            monitoringTask,
            startSignal.Task
        );

        lock (_gate)
        {
            _monitoringTasks.Add(instrument.Id, monitoringTask);
            _allTasks.Add(monitoringTask);
        }

        startSignal.SetResult();
    }

    /// <summary>
    /// Cancels and removes the monitoring task for a deleted instrument, if one
    /// is currently tracked.
    /// </summary>
    /// <param name="instrumentId">The ID of the deleted instrument.</param>
    async Task StopMonitoringTaskAsync(Guid instrumentId)
    {
        MonitoringTask? monitoringTask;
        lock (_gate)
        {
            _monitoringTasks.Remove(instrumentId, out monitoringTask);
        }

        if (monitoringTask is null)
        {
            return;
        }

        monitoringTask.Cancellation.Cancel();
        await monitoringTask.Completion;
        monitoringTask.Dispose();
        lock (_gate)
        {
            _allTasks.Remove(monitoringTask);
        }
    }

    /// <summary>
    /// Cancels and awaits every active or retired monitoring task before the
    /// hosted service exits.
    /// </summary>
    async Task StopAllMonitoringTasksAsync()
    {
        MonitoringTask[] tasks;
        lock (_gate)
        {
            tasks = _allTasks.ToArray();
            _monitoringTasks.Clear();
        }

        foreach (var task in tasks)
        {
            task.Cancellation.Cancel();
        }

        await Task.WhenAll(tasks.Select(task => task.Completion));

        foreach (var task in tasks)
        {
            task.Dispose();
        }

        lock (_gate)
        {
            _allTasks.Clear();
        }
    }

    /// <summary>
    /// Delays the first check to spread network activity across instruments,
    /// then repeatedly reserves and checks the instrument until canceled or
    /// removed.
    /// </summary>
    /// <param name="monitoringTask">The per-instrument task state.</param>
    /// <param name="startSignal">
    /// Releases the task after it has been added to the monitor's tracking
    /// collections.
    /// </param>
    async Task RunMonitoringTaskAsync(
        MonitoringTask monitoringTask,
        Task startSignal
    )
    {
        var cancellationToken = monitoringTask.Cancellation.Token;
        try
        {
            await startSignal.WaitAsync(cancellationToken);

            var initialDelay = TimeSpan.FromMilliseconds(
                Random.Shared.Next(1, (int)s_checkInterval.TotalMilliseconds + 1)
            );
            await Task.Delay(initialDelay, cancellationToken);

            while (true)
            {
                try
                {
                    using var reservation = await _stateStore.ReserveAsync(
                        monitoringTask.Instrument.Id,
                        cancellationToken
                    );
                    await CheckInstrumentAsync(
                        monitoringTask.Instrument,
                        reservation,
                        cancellationToken
                    );
                }
                catch (InstrumentStateStore.InstrumentInUseException)
                {
                    // Measurement owns the instrument; try again next interval.
                }
                catch (InstrumentStateStore.InstrumentNotFoundException)
                {
                    _logger.LogInformation(
                        "Stopping monitor for deleted instrument {InstrumentId}.",
                        monitoringTask.Instrument.Id
                    );
                    RemoveMonitoringTaskIfCurrent(monitoringTask);
                    return;
                }
                catch (OperationCanceledException) when (
                    cancellationToken.IsCancellationRequested
                )
                {
                    return;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Unexpected error while monitoring instrument {InstrumentId}.",
                        monitoringTask.Instrument.Id
                    );
                }

                await Task.Delay(s_checkInterval, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    /// Opens a session, queries the instrument identity, updates reachability,
    /// and persists any changed identity fields.
    /// </summary>
    /// <param name="instrument">The configuration used to open the session.</param>
    /// <param name="reservation">
    /// The exclusive lease used to update this instrument's runtime state.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the identity query and persistence operation.
    /// </param>
    /// <remarks>
    /// Communication failures are handled by marking the instrument offline.
    /// Other exceptions are logged by the monitoring loop.
    /// </remarks>
    async Task CheckInstrumentAsync(
        InstrumentDto instrument,
        InstrumentStateStore.InstrumentStateReservation reservation,
        CancellationToken cancellationToken
    )
    {
        InstrumentInformation information;
        try
        {
            await using var session = _sessionFactory.CreateInstrumentSession(
                instrument
            );
            information = await session.LoadInstrumentInformationAsync(
                cancellationToken
            );
        }
        catch (InstrumentCommunicationException exception)
        {
            _logger.LogWarning(
                exception,
                "Could not communicate with instrument {InstrumentId}.",
                instrument.Id
            );
            UpdateStatusIfChanged(reservation, InstrumentStatus.Offline);
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        UpdateStatusIfChanged(reservation, InstrumentStatus.Online);

        await UpdateStoredInstrumentInformationAsync(
            instrument.Id,
            information,
            cancellationToken
        );
    }

    /// <summary>
    /// Updates the reserved instrument state only when its status differs from
    /// the requested status, avoiding redundant subscriber notifications.
    /// </summary>
    /// <param name="reservation">The exclusive state lease.</param>
    /// <param name="status">The reachability status to apply.</param>
    static void UpdateStatusIfChanged(
        InstrumentStateStore.InstrumentStateReservation reservation,
        InstrumentStatus status
    )
    {
        var currentState = reservation.CurrentState;
        if (currentState.Status != status)
        {
            reservation.Update(currentState with { Status = status });
        }
    }

    /// <summary>
    /// Loads the persisted instrument and replaces its identity fields with the
    /// latest values reported by the instrument.
    /// </summary>
    /// <param name="instrumentId">The ID of the instrument to update.</param>
    /// <param name="information">The identity information returned by the session.</param>
    /// <param name="cancellationToken">
    /// Cancels database context creation, querying, or saving.
    /// </param>
    async Task UpdateStoredInstrumentInformationAsync(
        Guid instrumentId,
        InstrumentInformation information,
        CancellationToken cancellationToken
    )
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(
            cancellationToken
        );
        var instrument = await dbContext.Instruments.SingleOrDefaultAsync(
            candidate => candidate.Id == instrumentId,
            cancellationToken
        );
        if (instrument is null)
        {
            _logger.LogWarning(
                "Instrument {InstrumentId} is in the state store but not the database.",
                instrumentId
            );
            return;
        }

        // TODO: Detect and report identity mismatches instead of overwriting them.
        if (instrument.Manufacturer == information.Manufacturer
            && instrument.Model == information.Model
            && instrument.SerialNumber == information.SerialNumber
            && instrument.FirmwareVersion == information.FirmwareVersion)
        {
            return;
        }

        instrument.Manufacturer = information.Manufacturer;
        instrument.Model = information.Model;
        instrument.SerialNumber = information.SerialNumber;
        instrument.FirmwareVersion = information.FirmwareVersion;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Removes a completed task from the active-task map only if it is still
    /// the current task for its instrument.
    /// </summary>
    /// <param name="monitoringTask">
    /// The task that completed because its instrument was missing.
    /// </param>
    void RemoveMonitoringTaskIfCurrent(MonitoringTask monitoringTask)
    {
        lock (_gate)
        {
            if (_monitoringTasks.TryGetValue(
                    monitoringTask.Instrument.Id,
                    out var currentTask
                )
                && ReferenceEquals(currentTask, monitoringTask))
            {
                _monitoringTasks.Remove(monitoringTask.Instrument.Id);
            }
        }
    }

    /// <summary>
    /// Disposes completed tasks that are no longer the current task for any
    /// instrument. The caller must hold <see cref="_gate"/>.
    /// </summary>
    void PruneCompletedTasksUnderLock()
    {
        var completedTasks = _allTasks
            .Where(task =>
                task.Completion.IsCompleted
                && !_monitoringTasks.Values.Contains(task)
            )
            .ToArray();

        foreach (var task in completedTasks)
        {
            task.Dispose();
            _allTasks.Remove(task);
        }
    }

    /// <summary>
    /// Holds the configuration, cancellation source, and completion task for
    /// one instrument's periodic monitoring loop.
    /// </summary>
    sealed class MonitoringTask : IDisposable
    {
        /// <summary>
        /// Gets the instrument configuration used by this monitoring loop.
        /// </summary>
        public InstrumentDto Instrument { get; }

        /// <summary>
        /// Gets the cancellation source linked to host shutdown and task
        /// replacement or deletion.
        /// </summary>
        public CancellationTokenSource Cancellation { get; }

        /// <summary>
        /// Gets or sets the task running this instrument's monitoring loop.
        /// </summary>
        public Task Completion { get; set; } = Task.CompletedTask;

        /// <summary>
        /// Creates per-instrument monitoring state.
        /// </summary>
        /// <param name="instrument">The configuration to monitor.</param>
        /// <param name="cancellation">The task's linked cancellation source.</param>
        public MonitoringTask(
            InstrumentDto instrument,
            CancellationTokenSource cancellation
        )
        {
            Instrument = instrument;
            Cancellation = cancellation;
        }

        /// <summary>
        /// Releases the cancellation source after the monitoring task completes.
        /// </summary>
        public void Dispose()
        {
            Cancellation.Dispose();
        }
    }
}
