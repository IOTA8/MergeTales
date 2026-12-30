namespace MergeTales.Core.Replay
{
    /// <summary>One recorded command in a <see cref="ReplayLog"/>.</summary>
    public sealed class ReplayCommandEntry
    {
        /// <summary>Seconds since replay start on the session clock.</summary>
        public long TimeOffsetSeconds { get; }

        /// <summary>Stable command name.</summary>
        public string CommandName { get; }

        /// <summary>Typed arguments for the command.</summary>
        public ReplayArgs Args { get; }

        /// <summary>Optional FNV-1a hash of state before the command; null when not recorded.</summary>
        public uint? PreStateHash { get; }

        /// <summary>Creates a replay command entry.</summary>
        /// <param name="timeOffsetSeconds">Clock offset from start.</param>
        /// <param name="commandName">Stable command name.</param>
        /// <param name="args">Arguments; must not be null.</param>
        /// <param name="preStateHash">Optional pre-state hash.</param>
        public ReplayCommandEntry(
            long timeOffsetSeconds,
            string commandName,
            ReplayArgs args,
            uint? preStateHash = null)
        {
            TimeOffsetSeconds = timeOffsetSeconds;
            CommandName = commandName ?? throw new System.ArgumentNullException(nameof(commandName));
            Args = args ?? throw new System.ArgumentNullException(nameof(args));
            PreStateHash = preStateHash;
        }
    }
}
