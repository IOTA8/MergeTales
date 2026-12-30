namespace MergeTales.Core.Board
{
    /// <summary>Strategy for finding an empty board cell.</summary>
    public enum EmptyCellSearch
    {
        /// <summary>Spiral outward from a near coordinate.</summary>
        SpiralNearest = 0,

        /// <summary>Scan in row-major order from top-left.</summary>
        RowMajor = 1,

        /// <summary>
        /// Pick among empties using the session PRNG. Resolved by the caller that owns the PRNG
        /// (for example generator spawns); <see cref="BoardState.TryFindEmptyCell"/> has no PRNG and returns false.
        /// </summary>
        Random = 2
    }
}
