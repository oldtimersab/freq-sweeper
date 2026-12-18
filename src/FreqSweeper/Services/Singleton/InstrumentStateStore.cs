using System.Threading.Channels;

namespace FreqSweeper.Services.Singleton;

sealed class InstrumentStateStore
{
    readonly Lock _gate = new();
    readonly Dictionary<Guid, InstrumentState> _states = [];
    readonly Dictionary<Guid, Guid> _reservationTokens = [];
    readonly Dictionary<Guid, TaskCompletionSource> _reservationChangeSignals = [];
    readonly Dictionary<Guid, Channel<SubscriptionUpdate>> _subscribers = [];
    long _sequenceNumber;

    /// <summary>
    /// Indicates that the requested instrument does not exist in this store.
    /// </summary>
    public sealed class InstrumentNotFoundException : KeyNotFoundException
    {
        /// <summary>
        /// Gets the ID of the instrument that was not found.
        /// </summary>
        public Guid InstrumentId { get; }

        /// <summary>
        /// Creates an exception for a missing instrument.
        /// </summary>
        /// <param name="instrumentId">The ID of the missing instrument.</param>
        public InstrumentNotFoundException(Guid instrumentId)
            : base($"Instrument '{instrumentId}' was not found.")
        {
            InstrumentId = instrumentId;
        }
    }

    /// <summary>
    /// Indicates that the instrument is currently in use and cannot be reserved.
    /// </summary>
    public sealed class InstrumentInUseException : InvalidOperationException
    {
        /// <summary>
        /// Gets the ID of the instrument that is in use.
        /// </summary>
        public Guid InstrumentId { get; }

        /// <summary>
        /// Creates an exception for an instrument that is already in use.
        /// </summary>
        /// <param name="instrumentId">The ID of the instrument in use.</param>
        public InstrumentInUseException(Guid instrumentId)
            : base($"Instrument '{instrumentId}' is currently in use.")
        {
            InstrumentId = instrumentId;
        }
    }

    /// <summary>
    /// An exclusive capability to inspect, update, or delete one instrument's
    /// state. The store creates reservations and validates their token whenever
    /// they attempt to mutate state.
    /// </summary>
    public sealed class InstrumentStateReservation : IDisposable
    {
        readonly InstrumentStateStore _store;
        readonly Guid _instrumentId;
        readonly Guid _token;
        int _disposed;

        /// <summary>
        /// Gets the current state while this reservation remains active.
        /// </summary>
        public InstrumentState CurrentState
        {
            get
            {
                ThrowIfDisposed();
                return _store.GetReservedState(_instrumentId, _token);
            }
        }

        internal InstrumentStateReservation(
            InstrumentStateStore store,
            Guid instrumentId,
            Guid token
        )
        {
            _store = store;
            _instrumentId = instrumentId;
            _token = token;
        }

        /// <summary>
        /// Replaces this instrument's state and publishes the resulting update.
        /// </summary>
        /// <param name="state">The new state for this instrument.</param>
        public void Update(InstrumentState state)
        {
            ThrowIfDisposed();
            _store.UpdateReserved(_instrumentId, _token, state);
        }

        /// <summary>
        /// Removes this instrument from the store and publishes a deletion update.
        /// </summary>
        public void Delete()
        {
            ThrowIfDisposed();
            _store.DeleteReserved(_instrumentId, _token);
        }

        /// <summary>
        /// Releases this reservation. Repeated disposal has no effect.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                _store.ReleaseReservation(_instrumentId, _token);
            }
        }

        void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(
                Volatile.Read(ref _disposed) != 0,
                this
            );
        }
    }

    /// <summary>
    /// Inserts an instrument with an initial offline state. Insertion does not
    /// require a reservation because no state exists to reserve yet.
    /// </summary>
    /// <param name="instrument">The instrument to add.</param>
    public void Insert(InstrumentDto instrument)
    {
        ArgumentNullException.ThrowIfNull(instrument);

        var state = new InstrumentState
        {
            Instrument = instrument,
            Status = InstrumentStatus.Offline
        };
        var instrumentId = instrument.Id;

        lock (_gate)
        {
            if (_reservationTokens.ContainsKey(instrumentId))
            {
                throw new InvalidOperationException(
                    $"Instrument '{instrumentId}' is currently reserved."
                );
            }

            _states.Add(instrumentId, state);
            PublishUpsertedUnderLock(state);
        }
    }

    /// <summary>
    /// Reserves an instrument for exclusive state updates or deletion.
    /// If another lease is active, waits until the state changes or that lease
    /// is released, then checks again.
    /// </summary>
    /// <param name="instrumentId">The instrument to reserve.</param>
    /// <param name="cancellationToken">
    /// Cancels the wait for an active reservation to change or end.
    /// </param>
    /// <returns>The acquired reservation. Dispose it to release the instrument.</returns>
    /// <exception cref="InstrumentNotFoundException">
    /// The instrument does not exist when checked.
    /// </exception>
    /// <exception cref="InstrumentInUseException">
    /// The instrument is already in use, or becomes in use while waiting.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// The caller cancels while waiting for an active reservation.
    /// </exception>
    /// <remarks>
    /// A missing or in-use instrument fails immediately. Only contention with
    /// another active reservation causes this method to wait. After every
    /// signal it re-checks the instrument because a signal does not guarantee
    /// that the previous reservation has ended or that this caller will win.
    /// Waiters are not guaranteed to be served in FIFO order.
    /// </remarks>
    public async Task<InstrumentStateReservation> ReserveAsync(
        Guid instrumentId,
        CancellationToken cancellationToken = default
    )
    {
        while (true)
        {
            // Observe cancellation on every pass, including after a signal
            // wakes this caller to re-check the instrument.
            cancellationToken.ThrowIfCancellationRequested();

            Task waitForChange;
            lock (_gate)
            {
                // These conditions are terminal for this attempt: the
                // instrument cannot become reservable by waiting on a lease.
                if (!_states.TryGetValue(instrumentId, out var state))
                {
                    throw new InstrumentNotFoundException(instrumentId);
                }

                if (state.Status == InstrumentStatus.InUse)
                {
                    throw new InstrumentInUseException(instrumentId);
                }

                // The state checks and token insertion are protected by one
                // lock, so concurrent callers cannot both acquire a lease.
                if (!_reservationTokens.ContainsKey(instrumentId))
                {
                    var token = Guid.NewGuid();
                    _reservationTokens.Add(instrumentId, token);
                    return new InstrumentStateReservation(
                        this,
                        instrumentId,
                        token
                    );
                }

                // Register for the next signal while holding the same lock as
                // state changes and lease release. This prevents a change from
                // occurring between detecting contention and starting to wait.
                waitForChange = GetReservationChangeTaskUnderLock(instrumentId);
            }

            // Never await while holding _gate: the active holder needs it to
            // update state or release its lease. A state update can wake this
            // caller while the lease is still held, so the loop re-checks.
            await waitForChange.WaitAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Creates a subscription with an initial snapshot and a stream of later
    /// instrument-state changes.
    /// </summary>
    /// <returns>The snapshot and future updates for this subscription.</returns>
    public Subscription<InstrumentState> Subscribe()
    {
        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<SubscriptionUpdate>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false }
        );

        Snapshot<InstrumentState> snapshot;
        lock (_gate)
        {
            // Registration and snapshot capture are atomic with respect to
            // mutations, preventing a change from falling between the two.
            _subscribers.Add(subscriptionId, channel);
            snapshot = new Snapshot<InstrumentState>
            {
                SequenceNumber = _sequenceNumber,
                Items = _states.Values
                    .OrderBy(state => state.Instrument.Name)
                    .ToArray()
            };
        }

        return new Subscription<InstrumentState>(
            snapshot,
            channel.Reader.ReadAllAsync(),
            () => UnsubscribeAsync(subscriptionId)
        );
    }

    InstrumentState GetReservedState(Guid instrumentId, Guid token)
    {
        lock (_gate)
        {
            EnsureReservationUnderLock(instrumentId, token);
            return _states[instrumentId];
        }
    }

    void UpdateReserved(
        Guid instrumentId,
        Guid token,
        InstrumentState state
    )
    {
        ArgumentNullException.ThrowIfNull(state);
        ValidateInstrumentId(instrumentId, state);

        lock (_gate)
        {
            EnsureReservationUnderLock(instrumentId, token);
            _states[instrumentId] = state;
            PublishUpsertedUnderLock(state);
        }
    }

    void DeleteReserved(Guid instrumentId, Guid token)
    {
        lock (_gate)
        {
            EnsureReservationUnderLock(instrumentId, token);
            if (!_states.Remove(instrumentId))
            {
                throw new InvalidOperationException(
                    $"Instrument '{instrumentId}' no longer exists."
                );
            }

            SignalReservationChangeUnderLock(instrumentId);
            PublishUnderLock(
                new InstrumentDeleted
                {
                    SequenceNumber = ++_sequenceNumber,
                    InstrumentId = instrumentId
                }
            );
        }
    }

    void ReleaseReservation(Guid instrumentId, Guid token)
    {
        lock (_gate)
        {
            if (_reservationTokens.TryGetValue(instrumentId, out var currentToken)
                && currentToken == token)
            {
                _reservationTokens.Remove(instrumentId);
                SignalReservationChangeUnderLock(instrumentId);
            }
        }
    }

    ValueTask UnsubscribeAsync(Guid subscriptionId)
    {
        lock (_gate)
        {
            if (_subscribers.Remove(subscriptionId, out var channel))
            {
                channel.Writer.TryComplete();
            }
        }

        return ValueTask.CompletedTask;
    }

    void EnsureReservationUnderLock(Guid instrumentId, Guid token)
    {
        if (!_reservationTokens.TryGetValue(instrumentId, out var currentToken)
            || currentToken != token)
        {
            throw new InvalidOperationException(
                $"The reservation for instrument '{instrumentId}' is no longer active."
            );
        }

        if (!_states.ContainsKey(instrumentId))
        {
            throw new InvalidOperationException(
                $"Instrument '{instrumentId}' no longer exists."
            );
        }
    }

    void PublishUpsertedUnderLock(InstrumentState state)
    {
        SignalReservationChangeUnderLock(state.Instrument.Id);
        PublishUnderLock(
            new InstrumentUpserted
            {
                SequenceNumber = ++_sequenceNumber,
                State = state
            }
        );
    }

    void PublishUnderLock(SubscriptionUpdate update)
    {
        foreach (var channel in _subscribers.Values)
        {
            if (!channel.Writer.TryWrite(update))
            {
                throw new InvalidOperationException(
                    "Could not publish an instrument-state update to a subscriber."
                );
            }
        }
    }

    Task GetReservationChangeTaskUnderLock(Guid instrumentId)
    {
        if (!_reservationChangeSignals.TryGetValue(instrumentId, out var signal))
        {
            signal = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _reservationChangeSignals.Add(instrumentId, signal);
        }

        return signal.Task;
    }

    void SignalReservationChangeUnderLock(Guid instrumentId)
    {
        if (_reservationChangeSignals.Remove(instrumentId, out var signal))
        {
            signal.TrySetResult();
        }
    }

    static void ValidateInstrumentId(
        Guid instrumentId,
        InstrumentState state
    )
    {
        if (state.Instrument.Id != instrumentId)
        {
            throw new ArgumentException(
                "The instrument state ID must match the specified instrument ID.",
                nameof(state)
            );
        }
    }
}
