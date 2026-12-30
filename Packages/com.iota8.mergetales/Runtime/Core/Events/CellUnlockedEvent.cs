using MergeTales.Core.Board;

namespace MergeTales.Core.Events
{
    /// <summary>Raised when a locked cell becomes open after an adjacent merge.</summary>
    public readonly struct CellUnlockedEvent : IGameEvent
    {
        /// <summary>Unlocked cell.</summary>
        public readonly CellCoord Cell;

        /// <summary>Creates a cell-unlocked event.</summary>
        public CellUnlockedEvent(CellCoord cell)
        {
            Cell = cell;
        }
    }
}
