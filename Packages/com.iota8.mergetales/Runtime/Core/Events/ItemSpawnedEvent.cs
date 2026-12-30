using MergeTales.Core.Board;

namespace MergeTales.Core.Events
{
    /// <summary>Raised when a generator spawns an item onto the board.</summary>
    public readonly struct ItemSpawnedEvent : IGameEvent
    {
        /// <summary>Generator instance that produced the item.</summary>
        public readonly int GeneratorInstanceId;

        /// <summary>New item instance id.</summary>
        public readonly int InstanceId;

        /// <summary>Spawned item definition id.</summary>
        public readonly string ItemId;

        /// <summary>Cell where the item was placed.</summary>
        public readonly CellCoord Cell;

        /// <summary>Creates an item-spawned event.</summary>
        /// <param name="generatorInstanceId">Generator instance id.</param>
        /// <param name="instanceId">New instance id.</param>
        /// <param name="itemId">Spawned item id.</param>
        /// <param name="cell">Placement cell.</param>
        public ItemSpawnedEvent(int generatorInstanceId, int instanceId, string itemId, CellCoord cell)
        {
            GeneratorInstanceId = generatorInstanceId;
            InstanceId = instanceId;
            ItemId = itemId;
            Cell = cell;
        }
    }
}
