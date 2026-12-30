using MergeTales.Core.Board;

namespace MergeTales.Core.Generators
{
    /// <summary>Outcome of a successful generator spawn.</summary>
    public readonly struct SpawnResult
    {
        /// <summary>New item instance id.</summary>
        public readonly int InstanceId;

        /// <summary>Spawned item definition id.</summary>
        public readonly string ItemId;

        /// <summary>Cell where the item was placed.</summary>
        public readonly CellCoord Cell;

        /// <summary>Energy spent for this spawn.</summary>
        public readonly int EnergySpent;

        /// <summary>Charges remaining on the generator after the spawn.</summary>
        public readonly int ChargesLeft;

        /// <summary>Creates a spawn result.</summary>
        /// <param name="instanceId">New instance id.</param>
        /// <param name="itemId">Spawned item id.</param>
        /// <param name="cell">Placement cell.</param>
        /// <param name="energySpent">Energy spent.</param>
        /// <param name="chargesLeft">Charges left on the generator.</param>
        public SpawnResult(int instanceId, string itemId, CellCoord cell, int energySpent, int chargesLeft)
        {
            InstanceId = instanceId;
            ItemId = itemId;
            Cell = cell;
            EnergySpent = energySpent;
            ChargesLeft = chargesLeft;
        }
    }
}
