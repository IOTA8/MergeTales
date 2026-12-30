using System.Collections.Generic;

namespace MergeTales.Core.Replay
{
    /// <summary>Deterministic replay of a session (spec 6.12). In-memory; JSON export lives outside Core.</summary>
    public sealed class ReplayLog
    {
        private readonly List<ReplayCommandEntry> _commands = new List<ReplayCommandEntry>();

        /// <summary>Replay schema version.</summary>
        public int ReplayVersion { get; }

        /// <summary>Package version string for diagnostics (may be empty).</summary>
        public string PackageVersion { get; }

        /// <summary>Content version string for diagnostics (may be empty).</summary>
        public string ContentVersion { get; }

        /// <summary>PCG32 seed used to construct the session PRNG.</summary>
        public ulong Seed { get; }

        /// <summary>PCG32 stream selector (sequence) used with <see cref="Seed"/>.</summary>
        public ulong Sequence { get; }

        /// <summary>Session clock Unix seconds at replay start.</summary>
        public long StartUnixSeconds { get; }

        /// <summary>FNV-1a hash of the final state after all commands; 0 until set.</summary>
        public uint FinalStateHash { get; set; }

        /// <summary>Recorded commands in execution order.</summary>
        public IReadOnlyList<ReplayCommandEntry> Commands => _commands;

        /// <summary>Creates an empty replay log header.</summary>
        /// <param name="seed">PRNG seed.</param>
        /// <param name="sequence">PRNG stream selector.</param>
        /// <param name="startUnixSeconds">Clock at session start.</param>
        /// <param name="contentVersion">Optional content version.</param>
        /// <param name="packageVersion">Optional package version.</param>
        /// <param name="replayVersion">Schema version; default 1.</param>
        public ReplayLog(
            ulong seed,
            ulong sequence,
            long startUnixSeconds,
            string contentVersion = "",
            string packageVersion = "",
            int replayVersion = 1)
        {
            Seed = seed;
            Sequence = sequence;
            StartUnixSeconds = startUnixSeconds;
            ContentVersion = contentVersion ?? string.Empty;
            PackageVersion = packageVersion ?? string.Empty;
            ReplayVersion = replayVersion;
        }

        /// <summary>Appends a command entry.</summary>
        /// <param name="entry">Entry to append.</param>
        public void Add(ReplayCommandEntry entry)
        {
            if (entry == null)
            {
                throw new System.ArgumentNullException(nameof(entry));
            }

            _commands.Add(entry);
        }
    }
}
