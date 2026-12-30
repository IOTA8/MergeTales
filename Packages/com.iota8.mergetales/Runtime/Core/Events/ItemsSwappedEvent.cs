using MergeTales.Core.Board;

namespace MergeTales.Core.Events
{
    /// <summary>Raised when two items swap cells.</summary>
    public readonly struct ItemsSwappedEvent : IGameEvent
    {
        /// <summary>First cell.</summary>
        public readonly CellCoord A;

        /// <summary>Second cell.</summary>
        public readonly CellCoord B;

        /// <summary>Creates a swap event.</summary>
        public ItemsSwappedEvent(CellCoord a, CellCoord b)
        {
            A = a;
            B = b;
        }
    }
}
