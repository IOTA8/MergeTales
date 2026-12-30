using System;
using MergeTales.Core.Commands;

namespace MergeTales.Core.Replay
{
    /// <summary>Default <see cref="IReplayRecorder"/> that appends to a <see cref="ReplayLog"/>.</summary>
    public sealed class ReplayRecorder : IReplayRecorder
    {
        private readonly ReplayLog _log;

        /// <summary>Creates a recorder bound to an existing log.</summary>
        /// <param name="log">Target log.</param>
        public ReplayRecorder(ReplayLog log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Log being written.</summary>
        public ReplayLog Log => _log;

        /// <inheritdoc />
        public void Record(
            string commandName,
            long timeOffsetSeconds,
            Action<IReplayArgWriter> writeArgs,
            uint? preStateHash = null)
        {
            if (commandName == null)
            {
                throw new ArgumentNullException(nameof(commandName));
            }

            var args = new ReplayArgs();
            if (writeArgs != null)
            {
                writeArgs(args);
            }

            _log.Add(new ReplayCommandEntry(timeOffsetSeconds, commandName, args, preStateHash));
        }
    }
}
