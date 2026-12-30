using System;
using System.Collections.Generic;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Economy;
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
        private readonly Dictionary<Type, CommandBinding> _bindings = new Dictionary<Type, CommandBinding>();
        private readonly Dictionary<string, CommandBinding> _bindingsByName =
            new Dictionary<string, CommandBinding>(StringComparer.Ordinal);
        private readonly CommandBinding<DropCommand> _drop;
        private bool _executing;
        private bool _isDirty;
        private ReplayEventTrace _trace;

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
        /// Optional recorder that receives every handled command with its pre-state hash.
        /// Null disables recording.
        /// </summary>
        public IReplayRecorder ReplayRecorder { get; set; }

        /// <summary>Event trace used while a replay is being verified.</summary>
        internal ReplayEventTrace VerificationTrace { get; set; }

        /// <summary>
        /// Creates a session.
        /// </summary>
        /// <param name="content">Content database.</param>
        /// <param name="state">Runtime state.</param>
        /// <param name="clock">Clock (never read wall time inside Core except via this).</param>
        /// <param name="random">Session PRNG. Its state is mirrored into <see cref="GameState.Random"/>.</param>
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
            State.Random = Random.State;
            _drop = Bind(new DropCommandExecutor(), new DropCommandCodec());
            var economy = new EconomyService(Content);
            Bind(new GrantRewardsCommandExecutor(economy), new GrantRewardsCommandCodec());
            Bind(new SpendCurrencyCommandExecutor(economy), new SpendCurrencyCommandCodec());
        }

        /// <summary>Validates and applies a <see cref="DropCommand"/> (move, merge, or swap).</summary>
        /// <param name="command">Drop command.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute(in DropCommand command)
        {
            return Run(_drop, in command);
        }

        /// <summary>
        /// Validates and applies a command. Commands without a registered handler reject with
        /// <see cref="CommandFailure.UnknownContent"/>.
        /// </summary>
        /// <typeparam name="TCommand">Command struct type.</typeparam>
        /// <param name="command">Command to execute.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute<TCommand>(in TCommand command)
            where TCommand : struct, ICommand
        {
            if (_bindings.TryGetValue(typeof(TCommand), out CommandBinding binding))
            {
                return Run((CommandBinding<TCommand>)binding, in command);
            }

            BeginExecute();
            try
            {
                TickAt(Clock.UtcNowUnixSeconds);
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
        /// No-op until those services exist.
        /// </summary>
        public void Tick()
        {
            TickAt(Clock.UtcNowUnixSeconds);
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

        /// <summary>Registers a command type with its executor and replay codec.</summary>
        internal CommandBinding<TCommand> Bind<TCommand>(
            ICommandExecutor<TCommand> executor,
            ICommandCodec<TCommand> codec)
            where TCommand : struct, ICommand
        {
            var binding = new CommandBinding<TCommand>(executor, codec);
            if (_bindings.ContainsKey(typeof(TCommand)) || _bindingsByName.ContainsKey(binding.Name))
            {
                throw new InvalidOperationException($"Command '{binding.Name}' is already registered.");
            }

            _bindings.Add(typeof(TCommand), binding);
            _bindingsByName.Add(binding.Name, binding);
            return binding;
        }

        internal bool TryGetBinding(string name, out CommandBinding binding)
        {
            return _bindingsByName.TryGetValue(name, out binding);
        }

        /// <summary>Advances time to <paramref name="now"/> and returns the hash a command would start from.</summary>
        internal uint PrepareReplayStep(long now)
        {
            TickAt(now);
            State.Random = Random.State;
            return StateHasher.Hash(State);
        }

        private void TickAt(long now)
        {
            _ = now;
        }

        private CommandResult Run<TCommand>(CommandBinding<TCommand> binding, in TCommand command)
            where TCommand : struct, ICommand
        {
            BeginExecute();
            try
            {
                long now = Clock.UtcNowUnixSeconds;
                TickAt(now);
                IReplayRecorder recorder = ReplayRecorder;
                if (recorder == null && VerificationTrace == null)
                {
                    return Apply(binding, in command, now);
                }

                return ApplyTraced(binding, in command, now, recorder);
            }
            finally
            {
                Events.Observer = null;
                EndExecute();
            }
        }

        private CommandResult Apply<TCommand>(CommandBinding<TCommand> binding, in TCommand command, long now)
            where TCommand : struct, ICommand
        {
            CommandResult result = binding.Executor.Execute(this, in command);
            State.Random = Random.State;
            if (result.Succeeded)
            {
                State.CommandCounter++;
                // Stamped per command, not per tick, so the state hash ignores tick cadence.
                State.LastSeenUnixSeconds = now;
                _isDirty = true;
            }

            return result;
        }

        private CommandResult ApplyTraced<TCommand>(
            CommandBinding<TCommand> binding,
            in TCommand command,
            long now,
            IReplayRecorder recorder)
            where TCommand : struct, ICommand
        {
            State.Random = Random.State;
            uint preHash = recorder != null ? StateHasher.Hash(State) : 0u;
            ReplayEventTrace trace = VerificationTrace ?? (_trace ?? (_trace = new ReplayEventTrace()));
            trace.Reset();
            Events.Observer = trace;

            CommandResult result = Apply(binding, in command, now);
            Events.Observer = null;

            if (recorder != null)
            {
                var args = new ReplayArgs();
                binding.Codec.WriteArgs(in command, args);
                var entry = new ReplayCommandEntry(
                    now - recorder.StartUnixSeconds, binding.Name, args, preHash, result.Failure, trace.Events);
                recorder.Record(entry, StateHasher.Hash(State));
            }

            return result;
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
