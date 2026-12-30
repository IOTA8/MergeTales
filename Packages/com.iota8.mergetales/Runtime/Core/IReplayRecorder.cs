using System;
using MergeTales.Core.Commands;

namespace MergeTales.Core
{
    /// <summary>Receives executed commands (and optional pre-state hashes) for replay logs.</summary>
    public interface IReplayRecorder
    {
        /// <summary>Records one executed command with clock offset from session start.</summary>
        /// <param name="commandName">Stable command name (e.g. <c>drop</c>).</param>
        /// <param name="timeOffsetSeconds">Seconds since replay start on the session clock.</param>
        /// <param name="writeArgs">Writes typed command arguments; may be null when none.</param>
        /// <param name="preStateHash">Optional FNV-1a hash of state before the command.</param>
        void Record(
            string commandName,
            long timeOffsetSeconds,
            Action<IReplayArgWriter> writeArgs,
            uint? preStateHash = null);
    }
}
