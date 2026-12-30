using System;
using System.Collections.Generic;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Random;
using MergeTales.Core.Time;

namespace MergeTales.Core.Replay
{
    /// <summary>
    /// Re-executes a <see cref="ReplayLog"/> and checks state hashes, command outcomes and event
    /// sequences against the recording. Stops at the first divergence.
    /// </summary>
    public static class ReplayPlayer
    {
        /// <summary>
        /// Builds a fresh session from the log's seed and start time and replays the log on it.
        /// </summary>
        /// <param name="log">Recorded log.</param>
        /// <param name="content">Content the session was recorded with.</param>
        /// <param name="initialState">State at recording start; cloned, never mutated.</param>
        /// <param name="config">Optional session config.</param>
        /// <returns>Verification result holding the fresh session.</returns>
        public static ReplayResult Replay(
            ReplayLog log,
            ContentDatabase content,
            GameState initialState,
            SessionConfig config = null)
        {
            if (log == null)
            {
                throw new ArgumentNullException(nameof(log));
            }

            if (initialState == null)
            {
                throw new ArgumentNullException(nameof(initialState));
            }

            var session = new GameSession(
                content,
                initialState.Clone(),
                new ManualClock(log.StartUnixSeconds),
                new Pcg32Random(log.Seed, log.Sequence),
                config);
            return Run(session, log);
        }

        /// <summary>Replays <paramref name="log"/> on an existing session driven by a <see cref="ManualClock"/>.</summary>
        /// <param name="session">Session at the recording's starting state.</param>
        /// <param name="log">Recorded log.</param>
        /// <returns>Verification result.</returns>
        /// <exception cref="ArgumentException">When the session clock is not a <see cref="ManualClock"/>.</exception>
        public static ReplayResult Run(GameSession session, ReplayLog log)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (log == null)
            {
                throw new ArgumentNullException(nameof(log));
            }

            if (!(session.Clock is ManualClock clock))
            {
                throw new ArgumentException("Replay requires a ManualClock.", nameof(session));
            }

            if (log.ReplayVersion != ReplayLog.CurrentVersion)
            {
                return Fail(session, ReplayDivergence.UnsupportedVersion, -1, $"Unsupported replay version {log.ReplayVersion}.");
            }

            var trace = new ReplayEventTrace();
            session.VerificationTrace = trace;
            try
            {
                clock.Set(log.StartUnixSeconds);
                for (int i = 0; i < log.Commands.Count; i++)
                {
                    ReplayCommandEntry entry = log.Commands[i];
                    clock.Set(log.StartUnixSeconds + entry.TimeOffsetSeconds);
                    ReplayResult failure = Step(session, entry, i, trace);
                    if (failure != null)
                    {
                        return failure;
                    }
                }
            }
            finally
            {
                session.VerificationTrace = null;
            }

            session.State.Random = session.Random.State;
            uint finalHash = StateHasher.Hash(session.State);
            return finalHash == log.FinalStateHash
                ? new ReplayResult(session, ReplayDivergence.None, -1, null)
                : Fail(session, ReplayDivergence.FinalStateMismatch, -1, Describe(log.FinalStateHash, finalHash));
        }

        private static ReplayResult Step(GameSession session, ReplayCommandEntry entry, int index, ReplayEventTrace trace)
        {
            if (!session.TryGetBinding(entry.CommandName, out CommandBinding binding))
            {
                return Fail(session, ReplayDivergence.UnknownCommand, index, $"Unknown command '{entry.CommandName}'.");
            }

            uint preHash = session.PrepareReplayStep(session.Clock.UtcNowUnixSeconds);
            if (entry.PreStateHash.HasValue && entry.PreStateHash.Value != preHash)
            {
                return Fail(session, ReplayDivergence.PreStateMismatch, index, Describe(entry.PreStateHash.Value, preHash));
            }

            if (!binding.TryDecode(entry.Args, out Func<GameSession, CommandResult> run))
            {
                return Fail(session, ReplayDivergence.InvalidArguments, index, $"Malformed arguments for '{entry.CommandName}'.");
            }

            CommandResult result = run(session);
            if (result.Failure != entry.Failure)
            {
                return Fail(session, ReplayDivergence.OutcomeMismatch, index, $"Expected {entry.Failure}, got {result.Failure}.");
            }

            if (entry.HasEvents && !SameEvents(entry.Events, trace.Events))
            {
                return Fail(
                    session,
                    ReplayDivergence.EventMismatch,
                    index,
                    $"Expected [{string.Join(" ", entry.Events)}], got [{string.Join(" ", trace.Events)}].");
            }

            return null;
        }

        private static bool SameEvents(IReadOnlyList<string> expected, IReadOnlyList<string> actual)
        {
            if (expected.Count != actual.Count)
            {
                return false;
            }

            for (int i = 0; i < expected.Count; i++)
            {
                if (!string.Equals(expected[i], actual[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static string Describe(uint expected, uint actual)
        {
            return $"Expected hash {StateHasher.ToHex(expected)}, got {StateHasher.ToHex(actual)}.";
        }

        private static ReplayResult Fail(GameSession session, ReplayDivergence divergence, int index, string detail)
        {
            return new ReplayResult(session, divergence, index, detail);
        }
    }
}
