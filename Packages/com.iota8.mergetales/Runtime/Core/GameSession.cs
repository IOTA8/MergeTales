using System;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Events;
using MergeTales.Core.Random;
using MergeTales.Core.Replay;
using MergeTales.Core.Time;

namespace MergeTales.Core
{
    /// <summary>
    /// Application façade: executes commands, publishes events, applies ticks.
    /// </summary>
    public sealed class GameSession
    {
        private readonly DropCommandExecutor _dropExecutor;
        private readonly DropCommandCodec _dropCodec;
        private bool _executing;
        private bool _isDirty;
        private IReplayRecorder _replayRecorder;
        private long _replayStartUnixSeconds;

        /// <summary>Mutable runtime state.</summary>
        public GameState State { get; }

        /// <summary>Immutable content catalogue.</summary>
        public ContentDatabase Content { get; }

        /// <summary>Per-session event bus.</summary>
        public EventBus Events { get; }

        /// <summary>Injected clock.</summary>
        public IClock Clock { get; }

        /// <summary>Injected deterministic PRNG.</summary>
        public IRandom Random { get; }

        /// <summary>Session options.</summary>
        public SessionConfig Config { get; }

        /// <summary>True when an undo entry is available. Undo lands with D2 wiring.</summary>
        public bool CanUndo => false;

        /// <summary>True when state changed since the last <see cref="MarkSaved"/>.</summary>
        public bool IsDirty => _isDirty;

        /// <summary>
        /// Optional recorder for successful commands (spec 6.12). When set, time offsets are
        /// relative to the clock value at assignment (or the bound <see cref="ReplayLog.StartUnixSeconds"/>).
        /// </summary>
        public IReplayRecorder ReplayRecorder
        {
            get => _replayRecorder;
            set
            {
                _replayRecorder = value;
                if (value is ReplayRecorder concrete)
                {
                    _replayStartUnixSeconds = concrete.Log.StartUnixSeconds;
                }
                else
                {
                    _replayStartUnixSeconds = Clock.UtcNowUnixSeconds;
                }
            }
        }

        /// <summary>
        /// Creates a session.
        /// </summary>
        /// <param name="content">Content database.</param>
        /// <param name="state">Runtime state.</param>
        /// <param name="clock">Clock (never read wall time inside Core except via this).</param>
        /// <param name="random">Session PRNG.</param>
        /// <param name="config">Optional config; defaults to <see cref="SessionConfig.Default"/>.</param>
        /// <param name="events">Optional bus; a new bus is created when null.</param>
        public GameSession(
            ContentDatabase content,
            GameState state,
            IClock clock,
            IRandom random,
            SessionConfig config = null,
            EventBus events = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            State = state ?? throw new ArgumentNullException(nameof(state));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Random = random ?? throw new ArgumentNullException(nameof(random));
            Config = config ?? SessionConfig.Default;
            Events = events ?? new EventBus();
            _dropExecutor = new DropCommandExecutor();
            _dropCodec = new DropCommandCodec();
            State.Random = Random.State;
            State.LastSeenUnixSeconds = Clock.UtcNowUnixSeconds;
        }

        /// <summary>Validates and applies a <see cref="DropCommand"/> (move, merge, or swap).</summary>
        /// <param name="command">Drop command.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute(in DropCommand command)
        {
            BeginExecute();
            try
            {
                Tick();
                uint? preHash = null;
                if (_replayRecorder != null)
                {
                    SyncRandomIntoState();
                    preHash = StateHasher.Hash(State);
                }

                DropCommand captured = command;
                CommandResult result = _dropExecutor.Execute(this, in command);
                if (result.Succeeded)
                {
                    OnCommandSucceeded("drop", writer => _dropCodec.WriteArgs(in captured, writer), preHash);
                }

                return result;
            }
            finally
            {
                EndExecute();
            }
        }

        /// <summary>
        /// Validates and applies a command. Commands without a registered handler reject with
        /// <see cref="CommandFailure.UnknownContent"/>. Prefer the typed <see cref="Execute(in DropCommand)"/> overload for drops.
        /// </summary>
        /// <typeparam name="TCommand">Command struct type.</typeparam>
        /// <param name="command">Command to execute.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute<TCommand>(in TCommand command)
            where TCommand : struct, ICommand
        {
            if (typeof(TCommand) == typeof(DropCommand))
            {
                // Route without requiring callers to pick the overload; one box on this uncommon path.
                DropCommand drop = (DropCommand)(object)command;
                return Execute(in drop);
            }

            BeginExecute();
            try
            {
                Tick();
                CommandResult result = CommandResult.Reject(CommandFailure.UnknownContent);
                Events.Publish(new CommandRejectedEvent(command.Name, result.Failure));
                return result;
            }
            finally
            {
                EndExecute();
            }
        }

        /// <summary>
        /// Applies time-based updates (energy regen, generator recharge, bubble expiry).
        /// No-op until those services exist; still advances <see cref="GameState.LastSeenUnixSeconds"/>.
        /// </summary>
        public void Tick()
        {
            State.LastSeenUnixSeconds = Clock.UtcNowUnixSeconds;
        }

        /// <summary>Clears the dirty flag after a successful save.</summary>
        public void MarkSaved()
        {
            _isDirty = false;
        }

        /// <summary>Marks the session dirty (internal; used by command handlers).</summary>
        internal void MarkDirty()
        {
            _isDirty = true;
        }

        private void OnCommandSucceeded(
            string commandName,
            Action<IReplayArgWriter> writeArgs,
            uint? preStateHash)
        {
            SyncRandomIntoState();
            State.CommandCounter++;

            if (_replayRecorder == null)
            {
                return;
            }

            long offset = Clock.UtcNowUnixSeconds - _replayStartUnixSeconds;
            if (offset < 0)
            {
                offset = 0;
            }

            _replayRecorder.Record(commandName, offset, writeArgs, preStateHash);
        }

        private void SyncRandomIntoState()
        {
            State.Random = Random.State;
        }

        private void BeginExecute()
        {
            if (_executing)
            {
                throw new InvalidOperationException("Re-entrant GameSession.Execute is not allowed.");
            }

            _executing = true;
        }

        private void EndExecute()
        {
            _executing = false;
        }
    }
}
