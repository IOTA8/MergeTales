using MergeTales.Core.Replay;

namespace MergeTales.Core
{
    /// <summary>Receives every handled command executed by a <see cref="GameSession"/>, for replay logs.</summary>
    public interface IReplayRecorder
    {
        /// <summary>Session clock time (Unix seconds) that command offsets are measured from.</summary>
        long StartUnixSeconds { get; }

        /// <summary>Records one executed command.</summary>
        /// <param name="entry">Command, clock offset, outcome, pre-state hash and emitted events.</param>
        /// <param name="postStateHash">FNV-1a hash of the state after the command.</param>
        void Record(ReplayCommandEntry entry, uint postStateHash);
    }
}
