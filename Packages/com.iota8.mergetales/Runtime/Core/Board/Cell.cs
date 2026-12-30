namespace MergeTales.Core.Board
{
    /// <summary>One board cell. Returned by value from <see cref="BoardState.GetCell"/>; mutate only via BoardState.</summary>
    public struct Cell
    {
        /// <summary>Lock / playable-area state.</summary>
        public CellLock Lock;

        /// <summary>Living item instance id occupying this cell; 0 means empty.</summary>
        public int ItemInstanceId;

        /// <summary>True when no item occupies this cell.</summary>
        public bool IsEmpty => ItemInstanceId == 0;
    }
}
