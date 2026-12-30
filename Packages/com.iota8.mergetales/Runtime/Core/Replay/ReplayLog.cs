using System;
using System.Collections.Generic;

namespace MergeTales.Core.Replay
{
    /// <summary>
    /// Inputs and expected outcome of a recorded session: seed, start time and command stream.
    /// In-memory only; file formats are handled outside Core.
    /// </summary>
    public sealed class ReplayLog
    {
        /// <summary>Replay schema version written by this build.</summary>
        public const int CurrentVersion = 1;

        private readonly List<ReplayCommandEntry> _commands = new List<ReplayCommandEntry>();

        /// <summary>Replay schema version.</summary>
        public int ReplayVersion { get; }

        /// <summary>Package version string for diagnostics (may be empty).</summary>
        public string PackageVersion { get; }

        /// <summary>Content version string for diagnostics (may be empty).</summary>
        public string ContentVersion { get; }

        /// <summary>PCG32 seed used to construct the session PRNG.</summary>
        public ulong Seed { get; }

        /// <summary>PCG32 stream selector used with <see cref="Seed"/>.</summary>
        public ulong Sequence { get; }

        /// <summary>Session clock Unix seconds at replay start.</summary>
        public long StartUnixSeconds { get; }

        /// <summary>FNV-1a hash of the state after the last recorded command.</summary>
        public uint FinalStateHash { get; set; }

        /// <summary>Recorded commands in execution order.</summary>
        public IReadOnlyList<ReplayCommandEntry> Commands => _commands;

        /// <summary>Creates an empty replay log header.</summary>
        /// <param name="seed">PRNG seed.</param>
        /// <param name="startUnixSeconds">Clock at replay start.</param>
        /// <param name="sequence">PRNG stream selector.</param>
        /// <param name="contentVersion">Optional content version.</param>
        /// <param name="packageVersion">Optional package version.</param>
        /// <param name="replayVersion">Schema version.</param>
        public ReplayLog(
            ulong seed,
            long startUnixSeconds,
            ulong sequence = 54UL,
            string contentVersion = "",
            string packageVersion = "",
            int replayVersion = CurrentVersion)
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
            _commands.Add(entry ?? throw new ArgumentNullException(nameof(entry)));
        }
    }
}
