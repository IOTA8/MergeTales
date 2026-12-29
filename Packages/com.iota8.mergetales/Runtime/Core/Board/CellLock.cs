namespace MergeTales.Core.Board
{
    /// <summary>Playable-area and lock state of a board cell.</summary>
    public enum CellLock : byte
    {
        /// <summary>Open cell; item may be moved if not otherwise restricted.</summary>
        Open = 0,

        /// <summary>Visible item that cannot be moved; unlocks by adjacent merge or condition.</summary>
        Locked = 1,

        /// <summary>Hidden cell; revealed by progression.</summary>
        Fogged = 2,

        /// <summary>Not part of the playable area (shaped boards).</summary>
        Blocked = 3
    }
}
