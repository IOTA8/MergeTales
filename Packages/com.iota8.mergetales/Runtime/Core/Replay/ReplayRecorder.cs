using System;
using MergeTales.Core.Random;

namespace MergeTales.Core.Replay
{
    /// <summary>Default <see cref="IReplayRecorder"/> that appends to a <see cref="ReplayLog"/>.</summary>
    public sealed class ReplayRecorder : IReplayRecorder
    {
        /// <summary>Creates a recorder bound to an existing log.</summary>
        /// <param name="log">Target log.</param>
        public ReplayRecorder(ReplayLog log)
        {
            Log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Log being written. Its final hash is kept current after every command.</summary>
        public ReplayLog Log { get; }

        /// <inheritdoc />
        public long StartUnixSeconds => Log.StartUnixSeconds;

        /// <summary>
        /// Starts recording <paramref name="session"/> from its current clock time.
        /// The session PRNG must still be in the state produced by <paramref name="seed"/>.
        /// </summary>
        /// <param name="session">Session to record.</param>
        /// <param name="seed">Seed the session PRNG was created with.</param>
        /// <param name="sequence">Stream selector the session PRNG was created with.</param>
        /// <param name="contentVersion">Optional content version.</param>
        /// <param name="packageVersion">Optional package version.</param>
        /// <returns>The attached recorder.</returns>
        /// <exception cref="ArgumentException">When the seed does not match the session PRNG.</exception>
        public static ReplayRecorder Start(
            GameSession session,
            ulong seed,
            ulong sequence = 54UL,
            string contentVersion = "",
            string packageVersion = "")
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            RandomState expected = new Pcg32Random(seed, sequence).State;
            RandomState actual = session.Random.State;
            if (expected.State != actual.State || expected.Increment != actual.Increment)
            {
                throw new ArgumentException("Seed does not match the session PRNG state.", nameof(seed));
            }

            session.State.Random = actual;
            var log = new ReplayLog(seed, session.Clock.UtcNowUnixSeconds, sequence, contentVersion, packageVersion)
            {
                FinalStateHash = StateHasher.Hash(session.State)
            };
            var recorder = new ReplayRecorder(log);
            session.ReplayRecorder = recorder;
            return recorder;
        }

        /// <inheritdoc />
        public void Record(ReplayCommandEntry entry, uint postStateHash)
        {
            Log.Add(entry);
            Log.FinalStateHash = postStateHash;
        }
    }
}
