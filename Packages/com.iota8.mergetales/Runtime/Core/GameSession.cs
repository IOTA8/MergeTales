using System;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Energy;
using MergeTales.Core.Events;
using MergeTales.Core.Generators;
using MergeTales.Core.Random;
using MergeTales.Core.Time;

namespace MergeTales.Core
{
    /// <summary>
    /// Application façade: executes commands, publishes events, applies ticks.
    /// </summary>
    public sealed class GameSession
    {
        private readonly DropCommandExecutor _dropExecutor;
        private readonly TapGeneratorCommandExecutor _tapGeneratorExecutor;
        private readonly IEnergyService _energy;
        private readonly IGeneratorService _generators;
        private bool _executing;
        private bool _isDirty;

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
        /// Creates a session.
        /// </summary>
        /// <param name="content">Content database.</param>
        /// <param name="state">Runtime state.</param>
        /// <param name="clock">Clock (never read wall time inside Core except via this).</param>
        /// <param name="random">Session PRNG.</param>
        /// <param name="config">Optional config; defaults to <see cref="SessionConfig.Default"/>.</param>
        /// <param name="events">Optional bus; a new bus is created when null.</param>
        /// <param name="energy">Optional energy service; a default <see cref="EnergyService"/> is used when null.</param>
        /// <param name="generators">Optional generator service; a default <see cref="GeneratorService"/> is used when null.</param>
        public GameSession(
            ContentDatabase content,
            GameState state,
            IClock clock,
            IRandom random,
            SessionConfig config = null,
            EventBus events = null,
            IEnergyService energy = null,
            IGeneratorService generators = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            State = state ?? throw new ArgumentNullException(nameof(state));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Random = random ?? throw new ArgumentNullException(nameof(random));
            Config = config ?? SessionConfig.Default;
            Events = events ?? new EventBus();
            _energy = energy ?? new EnergyService();
            _generators = generators ?? new GeneratorService(_energy);
            _dropExecutor = new DropCommandExecutor();
            _tapGeneratorExecutor = new TapGeneratorCommandExecutor(_generators);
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
                return _dropExecutor.Execute(this, in command);
            }
            finally
            {
                EndExecute();
            }
        }

        /// <summary>Validates and applies a <see cref="SpendEnergyCommand"/>.</summary>
        /// <param name="command">Spend command.</param>
        /// <returns>Success or <see cref="CommandFailure.NotEnoughEnergy"/>.</returns>
        public CommandResult Execute(in SpendEnergyCommand command)
        {
            BeginExecute();
            try
            {
                Tick();
                return ApplySpend(in command);
            }
            finally
            {
                EndExecute();
            }
        }

        /// <summary>Validates and applies a <see cref="TapGeneratorCommand"/>.</summary>
        /// <param name="command">Tap-generator command.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute(in TapGeneratorCommand command)
        {
            BeginExecute();
            try
            {
                Tick();
                return _tapGeneratorExecutor.Execute(this, in command);
            }
            finally
            {
                EndExecute();
            }
        }

        /// <summary>
        /// Validates and applies a command. Commands without a registered handler reject with
        /// <see cref="CommandFailure.UnknownContent"/>. Prefer typed overloads for built-in commands.
        /// </summary>
        /// <typeparam name="TCommand">Command struct type.</typeparam>
        /// <param name="command">Command to execute.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute<TCommand>(in TCommand command)
            where TCommand : struct, ICommand
        {
            if (typeof(TCommand) == typeof(DropCommand))
            {
                DropCommand drop = (DropCommand)(object)command;
                return Execute(in drop);
            }

            if (typeof(TCommand) == typeof(SpendEnergyCommand))
            {
                SpendEnergyCommand spend = (SpendEnergyCommand)(object)command;
                return Execute(in spend);
            }

            if (typeof(TCommand) == typeof(TapGeneratorCommand))
            {
                TapGeneratorCommand tap = (TapGeneratorCommand)(object)command;
                return Execute(in tap);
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
        /// Applies time-based updates (energy regen and generator recharge).
        /// </summary>
        public void Tick()
        {
            long now = Clock.UtcNowUnixSeconds;
            EnergyConfig config = Content.Energy;
            EnergyState energy = State.Energy;
            int previous = energy.Current;
            int gained = _energy.ApplyRegen(energy, config, now);
            if (gained != 0 || previous != energy.Current)
            {
                Events.Publish(new EnergyChangedEvent(previous, energy.Current, config.MaxEnergy));
                MarkDirty();
            }

            _generators.ApplyRecharge(this, now);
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

        /// <summary>Energy service used by commands and ticks (internal for tests).</summary>
        internal IEnergyService EnergyService => _energy;

        /// <summary>Generator service used by commands and ticks (internal for tests).</summary>
        internal IGeneratorService GeneratorService => _generators;

        private CommandResult ApplySpend(in SpendEnergyCommand command)
        {
            if (command.Amount < 0)
            {
                CommandResult invalid = CommandResult.Reject(CommandFailure.UnknownContent);
                Events.Publish(new CommandRejectedEvent(command.Name, invalid.Failure));
                return invalid;
            }

            EnergyConfig config = Content.Energy;
            EnergyState energy = State.Energy;
            int previous = energy.Current;
            if (!_energy.TrySpend(energy, config, command.Amount, Clock.UtcNowUnixSeconds))
            {
                CommandResult rejected = CommandResult.Reject(CommandFailure.NotEnoughEnergy);
                Events.Publish(new CommandRejectedEvent(command.Name, rejected.Failure));
                return rejected;
            }

            if (previous != energy.Current)
            {
                Events.Publish(new EnergyChangedEvent(previous, energy.Current, config.MaxEnergy));
                MarkDirty();
            }

            return CommandResult.Ok();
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
