using System;

namespace MergeTales.Core.Chains
{
    /// <summary>Bit flags describing immutable item definition behaviour.</summary>
    [Flags]
    public enum ItemFlags
    {
        /// <summary>No special flags.</summary>
        None = 0,

        /// <summary>Item can be tapped to spawn other items.</summary>
        Generator = 1 << 0,

        /// <summary>Item merges into currency pickups.</summary>
        Currency = 1 << 1,

        /// <summary>Item cannot be sold.</summary>
        NotSellable = 1 << 2,

        /// <summary>Item cannot be stored in inventory.</summary>
        NotStorable = 1 << 3,

        /// <summary>Last tier of its chain (computed when content is built).</summary>
        MaxTier = 1 << 4
    }
}
