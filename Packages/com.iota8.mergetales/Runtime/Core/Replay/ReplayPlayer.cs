using System;
using MergeTales.Core.Commands;
using MergeTales.Core.Time;

namespace MergeTales.Core.Replay
{
    /// <summary>Re-executes a <see cref="ReplayLog"/> against a fresh <see cref="GameSession"/>.</summary>
    public static class ReplayPlayer
    {
        private static readonly DropCommandCodec DropCodec = new DropCommandCodec();

        /// <summary>
        /// Plays all recorded commands on <paramref name="session"/>, advancing a
        /// <see cref="ManualClock"/> to each entry's absolute Unix time.
        /// </summary>
        /// <param name="session">Session constructed with the replay seed and content.</param>
        /// <param name="log">Recorded log.</param>
        /// <param name="clock">Manual clock owned by the session; must match <see cref="GameSession.Clock"/>.</param>
        public static void Run(GameSession session, ReplayLog log, ManualClock clock)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (log == null)
            {
                throw new ArgumentNullException(nameof(log));
            }

            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (!ReferenceEquals(session.Clock, clock))
            {
                throw new ArgumentException("Clock must be the session clock.", nameof(clock));
            }

            for (int i = 0; i < log.Commands.Count; i++)
            {
                ReplayCommandEntry entry = log.Commands[i];
                long absolute = log.StartUnixSeconds + entry.TimeOffsetSeconds;
                if (clock.UtcNowUnixSeconds < absolute)
                {
                    clock.Set(absolute);
                }

                if (string.Equals(entry.CommandName, "drop", StringComparison.Ordinal))
                {
                    DropCommand drop = DropCodec.ReadArgs(entry.Args);
                    CommandResult result = session.Execute(drop);
                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Replay command {i} '{entry.CommandName}' was rejected: {result.Failure}.");
                    }
                }
                else
                {
                    throw new NotSupportedException(
                        $"Replay command '{entry.CommandName}' is not supported by this player yet.");
                }
            }
        }
    }
}
