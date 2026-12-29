using System;

namespace MergeTales.Core.Board
{
    /// <summary>Runtime flags on a live item instance (saved).</summary>
    [Flags]
    public enum ItemInstanceFlags : byte
    {
        /// <summary>No special state.</summary>
        None = 0,

        /// <summary>Inside a bubble (v0.2); cannot merge until popped or expired.</summary>
        Bubbled = 1 << 0,

        /// <summary>Covered in a web (v0.1); merge into it to free it; cannot be moved.</summary>
        Webbed = 1 << 1,

        /// <summary>Locked crate (v0.2); adjacent merges remove box layers.</summary>
        Boxed = 1 << 2
    }
}
