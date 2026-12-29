namespace MergeTales.Core.Board
{
    /// <summary>Strategy for finding an empty board cell.</summary>
    public enum EmptyCellSearch
    {
        /// <summary>Spiral outward from a near coordinate.</summary>
        SpiralNearest = 0,

        /// <summary>Scan in row-major order from top-left.</summary>
        RowMajor = 1,

        /// <summary>Pick among empties using the session PRNG (not implemented in C2b).</summary>
        Random = 2
    }
}
