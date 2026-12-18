namespace FreqSweeper.Services.Singleton;

sealed class MockInstrumentStateGenerator : BackgroundService
{
    const double MockMeasurementFailureProbability = 0.05;
    const double MockInstrumentOfflineProbability = 0.10;
    const double MockMeasurementStartProbability = 2.0 / 3.0;
    static readonly TimeSpan s_failedStatusDuration = TimeSpan.FromSeconds(5);
    static readonly TimeSpan s_updateInterval = TimeSpan.FromSeconds(1);
    static readonly Guid s_mockUserId = Guid.NewGuid();
    const string MockUserName = "Mock User";

    static readonly InstrumentDto[] s_mockInstrumentCatalog =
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

    readonly InstrumentStateStore _stateStore;
    readonly Dictionary<Guid, MockMeasurementRun> _measurementRuns = [];
    readonly Dictionary<Guid, DateTimeOffset> _failedInstrumentRecoveryTimes = [];

    public MockInstrumentStateGenerator(InstrumentStateStore stateStore)
    {
        _stateStore = stateStore;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var instrumentIds = new List<Guid>(s_mockInstrumentCatalog.Length);
        foreach (var instrument in s_mockInstrumentCatalog)
        {
            _stateStore.Insert(instrument);
            instrumentIds.Add(instrument.Id);
        }

        using var timer = new PeriodicTimer(s_updateInterval);
        var ticksUntilRandomInstrumentUpdate = 3;
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var recoveredFailures = await RestoreExpiredInstrumentFailuresAsync(
                    stoppingToken
                );
                UpdateMockMeasurements();

                ticksUntilRandomInstrumentUpdate--;
                if (ticksUntilRandomInstrumentUpdate == 0)
                {
                    ticksUntilRandomInstrumentUpdate = 3;
                    if (!recoveredFailures && instrumentIds.Count > 0)
                    {
                        await PublishRandomInstrumentStateUpdateAsync(
                            instrumentIds,
                            stoppingToken
                        );
                    }
                }
            }
        }
        finally
        {
            foreach (var run in _measurementRuns.Values)
            {
                run.Reservation.Dispose();
            }

            _measurementRuns.Clear();
        }
    }

    async Task<bool> RestoreExpiredInstrumentFailuresAsync(
        CancellationToken cancellationToken
    )
    {
        var now = DateTimeOffset.UtcNow;
        var expiredInstrumentIds = _failedInstrumentRecoveryTimes
            .Where(entry => entry.Value <= now)
            .Select(entry => entry.Key)
            .ToArray();
        var recoveredFailure = false;

        foreach (var instrumentId in expiredInstrumentIds)
        {
            try
            {
                using var reservation = await _stateStore.ReserveAsync(
                    instrumentId,
                    cancellationToken
                );
                var currentState = reservation.CurrentState;
                if (currentState.Status == InstrumentStatus.Failed)
                {
                    reservation.Update(
                        currentState with { Status = InstrumentStatus.Online }
                    );
                    recoveredFailure = true;
                }

                _failedInstrumentRecoveryTimes.Remove(instrumentId);
            }
            catch (InstrumentStateStore.InstrumentInUseException)
            {
                // Leave the recovery scheduled until the active measurement ends.
            }
            catch (InstrumentStateStore.InstrumentNotFoundException)
            {
                _failedInstrumentRecoveryTimes.Remove(instrumentId);
            }
        }

        return recoveredFailure;
    }

    void UpdateMockMeasurements()
    {
        foreach (var (instrumentId, run) in _measurementRuns.ToArray())
        {
            var currentState = run.Reservation.CurrentState;
            if (Random.Shared.NextDouble() < MockMeasurementFailureProbability)
            {
                run.Reservation.Update(
                    currentState with
                    {
                        Status = InstrumentStatus.Failed,
                        OngoingMeasurement = null
                    }
                );
                _failedInstrumentRecoveryTimes[instrumentId] =
                    DateTimeOffset.UtcNow + s_failedStatusDuration;
                CompleteMockMeasurement(instrumentId, run);
                continue;
            }

            var progress = Math.Min(
                100,
                run.Measurement.ProgressPercentage + Random.Shared.Next(1, 8)
            );
            if (progress == 100)
            {
                run.Reservation.Update(
                    currentState with
                    {
                        Status = InstrumentStatus.Online,
                        OngoingMeasurement = null
                    }
                );
                CompleteMockMeasurement(instrumentId, run);
                continue;
            }

            run.Measurement = run.Measurement with
            {
                ProgressPercentage = progress
            };
            run.Reservation.Update(
                currentState with { OngoingMeasurement = run.Measurement }
            );
        }
    }

    async Task PublishRandomInstrumentStateUpdateAsync(
        List<Guid> instrumentIds,
        CancellationToken cancellationToken
    )
    {
        var instrumentId = instrumentIds[Random.Shared.Next(instrumentIds.Count)];
        try
        {
            var reservation = await _stateStore.ReserveAsync(
                instrumentId,
                cancellationToken
            );
            var keepReservation = false;
            MockMeasurementRun? registeredRun = null;
            try
            {
                var currentState = reservation.CurrentState;
                var nextState = CreateNextState(currentState);
                if (nextState is null)
                {
                    return;
                }

                if (nextState.OngoingMeasurement is { } measurement)
                {
                    var run = new MockMeasurementRun(reservation, measurement);
                    _measurementRuns.Add(instrumentId, run);
                    registeredRun = run;
                    reservation.Update(nextState);
                    keepReservation = true;
                }
                else
                {
                    reservation.Update(nextState);
                }
            }
            finally
            {
                if (!keepReservation)
                {
                    if (registeredRun is not null)
                    {
                        _measurementRuns.Remove(instrumentId);
                    }

                    reservation.Dispose();
                }
            }
        }
        catch (InstrumentStateStore.InstrumentInUseException)
        {
            // A real or simulated measurement currently owns the instrument.
        }
        catch (InstrumentStateStore.InstrumentNotFoundException)
        {
            // A configured instrument may have been deleted after startup.
            instrumentIds.Remove(instrumentId);
        }
    }

    void CompleteMockMeasurement(
        Guid instrumentId,
        MockMeasurementRun run
    )
    {
        _measurementRuns.Remove(instrumentId);
        run.Reservation.Dispose();
    }

    static InstrumentState? CreateNextState(InstrumentState currentState)
    {
        if (currentState.Status == InstrumentStatus.Failed)
        {
            return null;
        }

        var nextStatus = currentState.Status switch
        {
            InstrumentStatus.Offline => Random.Shared.Next(2) == 0
                ? InstrumentStatus.Offline
                : InstrumentStatus.Online,
            InstrumentStatus.Online => SelectNextOnlineInstrumentStatus(),
            _ => throw new ArgumentOutOfRangeException(
                nameof(currentState),
                currentState.Status,
                "Unexpected status for a reservable instrument."
            )
        };
        var measurement = nextStatus == InstrumentStatus.InUse
            ? CreateMockOngoingMeasurement()
            : null;

        return nextStatus == currentState.Status
            ? null
            : currentState with
            {
                Status = nextStatus,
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

    static OngoingMeasurementState CreateMockOngoingMeasurement()
    {
        return new OngoingMeasurementState
        {
            MeasurementId = Guid.NewGuid(),
            Kind = MeasurementKind.FrequencySweep,
            UserId = s_mockUserId,
            UserName = MockUserName,
            ProgressPercentage = 0
        };
    }

    sealed class MockMeasurementRun
    {
        public InstrumentStateStore.InstrumentStateReservation Reservation { get; }
        public OngoingMeasurementState Measurement { get; set; }

        public MockMeasurementRun(
            InstrumentStateStore.InstrumentStateReservation reservation,
            OngoingMeasurementState measurement
        )
        {
            Reservation = reservation;
            Measurement = measurement;
        }
    }
}
