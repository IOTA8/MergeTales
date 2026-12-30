using System.Collections.Generic;
using MergeTales.Core.Board;

namespace MergeTales.Core.Generators
{
    /// <summary>Immutable generator definition (content). Linked from items via <c>ItemDefinition.GeneratorId</c>.</summary>
    public sealed class GeneratorDefinition
    {
        private readonly DropTableEntry[] _drops;
        private readonly int[] _weights;

        /// <summary>Stable generator id (for example <c>gen_item_a_05</c>).</summary>
        public string Id { get; }

        /// <summary>Tap or auto.</summary>
        public GeneratorKind Kind { get; }

        /// <summary>Weighted drop table; weights must be &gt; 0.</summary>
        public IReadOnlyList<DropTableEntry> Drops => _drops;

        /// <summary>Energy spent per successful spawn.</summary>
        public int EnergyCost { get; }

        /// <summary>Spawns before recharge; 0 means unlimited charges.</summary>
        public int MaxCharges { get; }

        /// <summary>Seconds to refill charges after depletion.</summary>
        public int RechargeSeconds { get; }

        /// <summary>Optional gem cost to skip recharge; 0 means not skippable.</summary>
        public int RechargeGemCost { get; }

        /// <summary>Optional next generator item id when this generator merges up.</summary>
        public string UpgradesToItemId { get; }

        /// <summary>Empty-cell search used when placing a spawn.</summary>
        public EmptyCellSearch SpawnSearch { get; }

        /// <summary>Drop weights in table order, cached so spawning does not allocate.</summary>
        internal int[] Weights => _weights;

        /// <summary>Creates a generator definition.</summary>
        /// <param name="id">Stable generator id.</param>
        /// <param name="kind">Generator kind.</param>
        /// <param name="drops">Weighted drop table; copied defensively.</param>
        /// <param name="energyCost">Energy per spawn.</param>
        /// <param name="maxCharges">Max charges; 0 = unlimited.</param>
        /// <param name="rechargeSeconds">Seconds to refill.</param>
        /// <param name="rechargeGemCost">Gem skip cost; 0 = none.</param>
        /// <param name="upgradesToItemId">Optional upgrade item id.</param>
        /// <param name="spawnSearch">Spawn cell search strategy.</param>
        public GeneratorDefinition(
            string id,
            GeneratorKind kind,
            IReadOnlyList<DropTableEntry> drops,
            int energyCost = 1,
            int maxCharges = 0,
            int rechargeSeconds = 0,
            int rechargeGemCost = 0,
            string upgradesToItemId = null,
            EmptyCellSearch spawnSearch = EmptyCellSearch.SpiralNearest)
        {
            Id = id;
            Kind = kind;
            int count = drops != null ? drops.Count : 0;
            _drops = new DropTableEntry[count];
            _weights = new int[count];
            for (int i = 0; i < count; i++)
            {
                _drops[i] = drops[i];
                _weights[i] = drops[i] != null ? drops[i].Weight : 0;
            }

            EnergyCost = energyCost < 0 ? 0 : energyCost;
            MaxCharges = maxCharges < 0 ? 0 : maxCharges;
            RechargeSeconds = rechargeSeconds < 0 ? 0 : rechargeSeconds;
            RechargeGemCost = rechargeGemCost < 0 ? 0 : rechargeGemCost;
            UpgradesToItemId = upgradesToItemId;
            SpawnSearch = spawnSearch;
        }
    }
}
