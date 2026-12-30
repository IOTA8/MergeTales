using System;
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

            return Validate(session, generatorInstanceId, out _, out _, out _, out reason);
        }

        private static bool Validate(
            GameSession session,
            int generatorInstanceId,
            out CellCoord generatorCell,
            out ItemInstance item,
            out GeneratorDefinition def,
            out CommandFailure reason)
        {
            if (!TryResolve(session, generatorInstanceId, out generatorCell, out item, out def, out reason))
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

            if (!HasSpawnCell(session.State.Board, generatorCell, def.SpawnSearch))
            {
                reason = CommandFailure.BoardFull;
                return false;
            }

            return true;
        }

        /// <inheritdoc />
        public SpawnResult Spawn(GameSession session, int generatorInstanceId)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            // Validate before touching RNG / energy / charges (reject paths must be side-effect free).
            if (!Validate(session, generatorInstanceId, out CellCoord near, out ItemInstance item, out GeneratorDefinition def, out _))
            {
                return default;
            }

            BoardState board = session.State.Board;
            long now = session.Clock.UtcNowUnixSeconds;
            string itemId = PickDrop(session.Random, def);
            CellCoord cell = FindSpawnCell(board, session.Random, near, def.SpawnSearch);
            int instanceId = board.PlaceNewItem(itemId, cell, ItemInstanceFlags.None);
            _energy.TrySpend(session.State.Energy, session.Content.Energy, def.EnergyCost, now);
            int chargesLeft = ConsumeCharge(item, def, now);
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
                if (gen.ChargesRemaining > 0)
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

            return true;
        }

        private static bool HasCharge(ItemInstance item, GeneratorDefinition def)
        {
            if (def.MaxCharges <= 0)
            {
                return true;
            }

            // Generators created by a merge or a spawn have no state yet and start fully charged.
            GeneratorInstanceState gen = item.Generator;
            return gen == null || gen.ChargesRemaining > 0;
        }

        private static int ConsumeCharge(ItemInstance item, GeneratorDefinition def, long nowUnixSeconds)
        {
            if (item.Generator == null)
            {
                item.Generator = new GeneratorInstanceState(def.MaxCharges);
            }

            if (def.MaxCharges <= 0)
            {
                return 0;
            }

            GeneratorInstanceState gen = item.Generator;
            gen.ChargesRemaining--;
            if (gen.ChargesRemaining == 0)
            {
                gen.RechargeStartedUnixSeconds = nowUnixSeconds;
            }

            return gen.ChargesRemaining;
        }

        private static string PickDrop(IRandom random, GeneratorDefinition def)
        {
            return def.Drops[random.NextWeighted(def.Weights)].ItemId;
        }

        // Must not consume RNG: this runs on the validation path.
        private static bool HasSpawnCell(BoardState board, CellCoord near, EmptyCellSearch search)
        {
            return search == EmptyCellSearch.Random
                ? board.CountEmptyCells() > 0
                : board.TryFindEmptyCell(near, search, out _);
        }

        private static CellCoord FindSpawnCell(BoardState board, IRandom random, CellCoord near, EmptyCellSearch search)
        {
            if (search != EmptyCellSearch.Random)
            {
                board.TryFindEmptyCell(near, search, out CellCoord found);
                return found;
            }

            int pick = random.NextInt(0, board.CountEmptyCells());
            for (int i = 0; i < board.CellCount; i++)
            {
                CellCoord coord = CellCoord.FromIndex(i, board.Width);
                Cell cell = board.GetCell(coord);
                if (cell.IsEmpty && cell.Lock == CellLock.Open && pick-- == 0)
                {
                    return coord;
                }
            }

            throw new InvalidOperationException("Validated spawn cell disappeared.");
        }
    }
}
