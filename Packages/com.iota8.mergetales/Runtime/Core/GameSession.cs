using System;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Events;
using MergeTales.Core.Random;
using MergeTales.Core.Time;

namespace MergeTales.Core
{
    /// <summary>
    /// Application façade: executes commands, publishes events, applies ticks.
    /// Skeleton: command handlers are not registered yet (DropCommand arrives in C4).
    /// </summary>
    public sealed class GameSession
    {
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

        /// <summary>True when an undo entry is available. Skeleton always returns false.</summary>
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
        }

        /// <summary>
        /// Validates and applies a command. Skeleton has no handlers yet and rejects with
        /// <see cref="CommandFailure.UnknownContent"/> while publishing <see cref="CommandRejectedEvent"/>.
        /// </summary>
        /// <typeparam name="TCommand">Command struct type.</typeparam>
        /// <param name="command">Command to execute.</param>
        /// <returns>Success or typed rejection.</returns>
        public CommandResult Execute<TCommand>(in TCommand command)
            where TCommand : struct, ICommand
        {
            if (_executing)
            {
                throw new InvalidOperationException("Re-entrant GameSession.Execute is not allowed.");
            }

            _executing = true;
            try
            {
                Tick();

                // Skeleton: handlers land with DropCommand (C4) and later features.
                CommandResult result = CommandResult.Reject(CommandFailure.UnknownContent);
                Events.Publish(new CommandRejectedEvent(command.Name, result.Failure));
                return result;
            }
            finally
            {
                _executing = false;
            }
        }

        /// <summary>
        /// Applies time-based updates (energy regen, generator recharge, bubble expiry).
        /// Skeleton is a no-op until those services exist.
        /// </summary>
        public void Tick()
        {
            // Intentionally empty in the C3b skeleton.
            _ = Clock.UtcNowUnixSeconds;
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
    }
}
