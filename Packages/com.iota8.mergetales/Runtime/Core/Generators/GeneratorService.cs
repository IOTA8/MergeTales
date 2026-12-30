using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Energy;
using MergeTales.Core.Random;

namespace MergeTales.Core.Generators
{
    /// <summary>Tap-generator spawn and recharge rules (spec 5.5 / 6.5).</summary>
    public sealed class GeneratorService : IGeneratorService
    {
        private readonly IEnergyService _energy;

        /// <summary>Creates a generator service.</summary>
        /// <param name="energy">Energy service used to spend on spawn.</param>
        public GeneratorService(IEnergyService energy = null)
        {
            _energy = energy ?? new EnergyService();
        }

        /// <inheritdoc />
        public bool CanSpawn(GameSession session, int generatorInstanceId, out CommandFailure reason)
        {
            reason = CommandFailure.None;
            if (session == null)
            {
                reason = CommandFailure.UnknownContent;
                return false;
            }

            if (!TryResolve(session, generatorInstanceId, out _, out ItemInstance item, out GeneratorDefinition def, out reason))
            {
                return false;
            }

            if (!HasCharge(item, def))
            {
                reason = CommandFailure.GeneratorRecharging;
                return false;
            }

            // Regen is applied in Tick before commands; compare against current energy.
            if (session.State.Energy.Current < def.EnergyCost)
            {
                reason = CommandFailure.NotEnoughEnergy;
                return false;
            }

            if (!TryFindSpawnCell(session.State.Board, item.InstanceId, def, out _))
            {
                reason = CommandFailure.BoardFull;
                return false;
            }

            return true;
        }

        /// <inheritdoc />
        public SpawnResult Spawn(GameSession session, int generatorInstanceId)
        {
            // Validate before touching RNG / energy / charges (reject paths must be side-effect free).
            if (!TryResolve(session, generatorInstanceId, out _, out ItemInstance item, out GeneratorDefinition def, out _))
            {
                return default;
            }

            if (!HasCharge(item, def) ||
                session.State.Energy.Current < def.EnergyCost ||
                !TryFindSpawnCell(session.State.Board, item.InstanceId, def, out CellCoord cell))
            {
                return default;
            }

            string itemId = PickDrop(session.Random, def);
            int instanceId = session.State.Board.PlaceNewItem(itemId, cell, ItemInstanceFlags.None);
            _energy.TrySpend(
                session.State.Energy,
                session.Content.Energy,
                def.EnergyCost,
                session.Clock.UtcNowUnixSeconds);
            int chargesLeft = ConsumeCharge(item, def, session.Clock.UtcNowUnixSeconds);
            return new SpawnResult(instanceId, itemId, cell, def.EnergyCost, chargesLeft);
        }

        /// <inheritdoc />
        public void ApplyRecharge(GameSession session, long nowUnixSeconds)
        {
            if (session == null)
            {
                return;
            }

            foreach (ItemInstance item in session.State.Board.AllInstances)
            {
                if (item.Generator == null)
                {
                    continue;
                }

                if (!session.Content.TryGetItem(item.ItemId, out ItemDefinition itemDef) ||
                    string.IsNullOrEmpty(itemDef.GeneratorId) ||
                    !session.Content.TryGetGenerator(itemDef.GeneratorId, out GeneratorDefinition def) ||
                    def.MaxCharges <= 0)
                {
                    continue;
                }

                GeneratorInstanceState gen = item.Generator;
                if (gen.ChargesRemaining > 0 || gen.RechargeStartedUnixSeconds == 0)
                {
                    continue;
                }

                if (nowUnixSeconds < gen.RechargeStartedUnixSeconds)
                {
                    gen.RechargeStartedUnixSeconds = nowUnixSeconds;
                    continue;
                }

                long elapsed = nowUnixSeconds - gen.RechargeStartedUnixSeconds;
                if (def.RechargeSeconds <= 0 || elapsed >= def.RechargeSeconds)
                {
                    gen.ChargesRemaining = def.MaxCharges;
                    gen.RechargeStartedUnixSeconds = 0;
                }
            }
        }

        private static bool TryResolve(
            GameSession session,
            int generatorInstanceId,
            out CellCoord generatorCell,
            out ItemInstance item,
            out GeneratorDefinition def,
            out CommandFailure reason)
        {
            generatorCell = default;
            item = null;
            def = null;
            reason = CommandFailure.None;

            BoardState board = session.State.Board;
            item = board.GetItem(generatorInstanceId);
            if (item == null || item.Location != ItemLocation.Board)
            {
                reason = CommandFailure.SourceEmpty;
                return false;
            }

            if (!board.TryGetCoord(generatorInstanceId, out generatorCell))
            {
                reason = CommandFailure.SourceEmpty;
                return false;
            }

            if (board.GetCell(generatorCell).Lock != CellLock.Open)
            {
                reason = CommandFailure.CellLocked;
                return false;
            }

            if ((item.Flags & ItemInstanceFlags.Webbed) != 0 ||
                (item.Flags & ItemInstanceFlags.Boxed) != 0)
            {
                reason = CommandFailure.ItemNotMovable;
                return false;
            }

            if (!session.Content.TryGetItem(item.ItemId, out ItemDefinition itemDef))
            {
                reason = CommandFailure.UnknownContent;
                return false;
            }

            if ((itemDef.Flags & ItemFlags.Generator) == 0 ||
                string.IsNullOrEmpty(itemDef.GeneratorId) ||
                !session.Content.TryGetGenerator(itemDef.GeneratorId, out def))
            {
                reason = CommandFailure.UnknownContent;
                return false;
            }

            if (def.Kind != GeneratorKind.Tap || def.Drops.Count == 0)
            {
                reason = CommandFailure.UnknownContent;
                return false;
            }

            if (item.Generator == null && def.MaxCharges > 0)
            {
                reason = CommandFailure.GeneratorRecharging;
                return false;
            }

            return true;
        }

        private static bool HasCharge(ItemInstance item, GeneratorDefinition def)
        {
            if (def.MaxCharges <= 0)
            {
                return true;
            }

            GeneratorInstanceState gen = item.Generator;
            return gen != null && gen.ChargesRemaining > 0;
        }

        private static int ConsumeCharge(ItemInstance item, GeneratorDefinition def, long nowUnixSeconds)
        {
            if (def.MaxCharges <= 0)
            {
                return 0;
            }

            GeneratorInstanceState gen = item.Generator;
            if (gen.ChargesRemaining > 0)
            {
                gen.ChargesRemaining--;
            }

            if (gen.ChargesRemaining == 0)
            {
                gen.RechargeStartedUnixSeconds = nowUnixSeconds;
            }

            return gen.ChargesRemaining;
        }

        private static string PickDrop(IRandom random, GeneratorDefinition def)
        {
            int count = def.Drops.Count;
            var weights = new int[count];
            for (int i = 0; i < count; i++)
            {
                weights[i] = def.Drops[i].Weight;
            }

            return def.Drops[random.NextWeighted(weights)].ItemId;
        }

        private static bool TryFindSpawnCell(
            BoardState board,
            int generatorInstanceId,
            GeneratorDefinition def,
            out CellCoord cell)
        {
            cell = default;
            if (!board.TryGetCoord(generatorInstanceId, out CellCoord near))
            {
                return false;
            }

            return board.TryFindEmptyCell(near, def.SpawnSearch, out cell);
        }
    }
}
