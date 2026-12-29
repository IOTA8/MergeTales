namespace MergeTales.Core.Board
{
    /// <summary>Where a live item instance currently resides.</summary>
    public enum ItemLocation : byte
    {
        /// <summary>On the board.</summary>
        Board = 0,

        /// <summary>In inventory storage.</summary>
        Inventory = 1
    }
}
