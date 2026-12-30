namespace MergeTales.Core.Replay
{
    /// <summary>Where a replay first departed from its recording.</summary>
    public enum ReplayDivergence : byte
    {
        /// <summary>The replay matched the recording.</summary>
        None = 0,

        /// <summary>The log uses an unsupported schema version.</summary>
        UnsupportedVersion,

        /// <summary>A recorded command name has no handler.</summary>
        UnknownCommand,

        /// <summary>Recorded arguments could not be decoded.</summary>
        InvalidArguments,

        /// <summary>State before a command differs from the recording.</summary>
        PreStateMismatch,

        /// <summary>A command's success or failure differs from the recording.</summary>
        OutcomeMismatch,

        /// <summary>Events emitted by a command differ from the recording.</summary>
        EventMismatch,

        /// <summary>The final state differs from the recording.</summary>
        FinalStateMismatch
    }

    /// <summary>Outcome of running a <see cref="ReplayLog"/>.</summary>
    public sealed class ReplayResult
    {
        internal ReplayResult(GameSession session, ReplayDivergence divergence, int commandIndex, string detail)
        {
            Session = session;
            Divergence = divergence;
            CommandIndex = commandIndex;
            Detail = detail ?? string.Empty;
        }

        /// <summary>Session the replay ran on, holding the resulting state.</summary>
        public GameSession Session { get; }

        /// <summary>First divergence found, or <see cref="ReplayDivergence.None"/>.</summary>
        public ReplayDivergence Divergence { get; }

        /// <summary>Index of the diverging command; -1 when not tied to one command.</summary>
        public int CommandIndex { get; }

        /// <summary>Human-readable description of the divergence; empty on success.</summary>
        public string Detail { get; }

        /// <summary>True when state, outcomes and events all matched the recording.</summary>
        public bool Matched => Divergence == ReplayDivergence.None;
    }
}
