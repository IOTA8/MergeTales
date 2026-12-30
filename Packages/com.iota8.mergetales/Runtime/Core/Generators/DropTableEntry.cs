namespace MergeTales.Core.Generators
{
    /// <summary>One weighted outcome in a generator drop table. Immutable.</summary>
    public sealed class DropTableEntry
    {
        /// <summary>Stable item id to spawn.</summary>
        public string ItemId { get; }

        /// <summary>Relative weight; must be &gt; 0.</summary>
        public int Weight { get; }

        /// <summary>Creates a drop-table entry.</summary>
        /// <param name="itemId">Item id to spawn.</param>
        /// <param name="weight">Relative weight; must be &gt; 0.</param>
        public DropTableEntry(string itemId, int weight)
        {
            ItemId = itemId;
            Weight = weight;
        }
    }
}
