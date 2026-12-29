using MergeTales.Core.Board;

namespace MergeTales.Core.Events
{
    /// <summary>Raised when an item moves from one cell to another.</summary>
    public readonly struct ItemMovedEvent : IGameEvent
    {
        /// <summary>Source cell.</summary>
        public readonly CellCoord From;

        /// <summary>Destination cell.</summary>
        public readonly CellCoord To;

        /// <summary>Moved instance id.</summary>
        public readonly int InstanceId;

        /// <summary>Creates an item-moved event.</summary>
        /// <param name="from">Source cell.</param>
        /// <param name="to">Destination cell.</param>
        /// <param name="instanceId">Moved instance id.</param>
        public ItemMovedEvent(CellCoord from, CellCoord to, int instanceId)
        {
            From = from;
            To = to;
            InstanceId = instanceId;
        }
    }
}
