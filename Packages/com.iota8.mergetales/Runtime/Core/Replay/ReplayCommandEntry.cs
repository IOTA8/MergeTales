using System;
using System.Collections.Generic;
using MergeTales.Core.Commands;

namespace MergeTales.Core.Replay
{
    /// <summary>One recorded command in a <see cref="ReplayLog"/>.</summary>
    public sealed class ReplayCommandEntry
    {
        private readonly string[] _events;

        /// <summary>Seconds since replay start on the session clock; negative if the clock moved backwards.</summary>
        public long TimeOffsetSeconds { get; }

        /// <summary>Stable command name.</summary>
        public string CommandName { get; }

        /// <summary>Typed arguments for the command (read-only).</summary>
        public ReplayArgs Args { get; }

        /// <summary>FNV-1a hash of the state before the command; null when not recorded.</summary>
        public uint? PreStateHash { get; }

        /// <summary>Recorded outcome; <see cref="CommandFailure.None"/> means success.</summary>
        public CommandFailure Failure { get; }

        /// <summary>Events emitted by the command, in publish order. Empty when not recorded.</summary>
        public IReadOnlyList<string> Events => _events;

        /// <summary>True when <see cref="Events"/> should be compared during replay.</summary>
        public bool HasEvents { get; }

        /// <summary>Creates a replay command entry and freezes <paramref name="args"/>.</summary>
        /// <param name="timeOffsetSeconds">Clock offset from start.</param>
        /// <param name="commandName">Stable command name.</param>
        /// <param name="args">Arguments; must not be null.</param>
        /// <param name="preStateHash">Optional pre-state hash.</param>
        /// <param name="failure">Recorded outcome.</param>
        /// <param name="events">Emitted events, or null to skip event comparison.</param>
        public ReplayCommandEntry(
            long timeOffsetSeconds,
            string commandName,
            ReplayArgs args,
            uint? preStateHash = null,
            CommandFailure failure = CommandFailure.None,
            IReadOnlyList<string> events = null)
        {
            TimeOffsetSeconds = timeOffsetSeconds;
            CommandName = commandName ?? throw new ArgumentNullException(nameof(commandName));
            Args = args ?? throw new ArgumentNullException(nameof(args));
            Args.Freeze();
            PreStateHash = preStateHash;
            Failure = failure;
            HasEvents = events != null;
            _events = events == null || events.Count == 0 ? Array.Empty<string>() : new string[events.Count];
            for (int i = 0; i < _events.Length; i++)
            {
                _events[i] = events[i];
            }
        }
    }
}
