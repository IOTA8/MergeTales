using System;
using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Energy;
using MergeTales.Core.Events;
using MergeTales.Core.Generators;
using MergeTales.Core.Random;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core.Generators
{
    public sealed class GeneratorTests
    {
        [Test]
        public void TapGenerator_SpawnsNearestEmpty_SpendsEnergyAndCharge()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 10, width: 3, height: 1);
            int genId = PlaceGenerator(session, new CellCoord(0, 0), charges: 3);
            RandomState rngBefore = session.Random.State;

            ItemSpawnedEvent? spawned = null;
            session.Events.Subscribe<ItemSpawnedEvent>(e => spawned = e);

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance drop), Is.True);
            Assert.That(drop.ItemId, Is.EqualTo("item_a_01"));
            Assert.That(session.State.Energy.Current, Is.EqualTo(9));
            Assert.That(session.State.Board.GetItem(genId).Generator.ChargesRemaining, Is.EqualTo(2));
            Assert.That(session.Random.State.State, Is.Not.EqualTo(rngBefore.State));
            Assert.That(spawned.HasValue, Is.True);
            Assert.That(spawned.Value.GeneratorInstanceId, Is.EqualTo(genId));
            Assert.That(spawned.Value.Cell, Is.EqualTo(new CellCoord(1, 0)));
        }

        [Test]
        public void TapGenerator_BoardFull_RejectsAndDoesNotSpendEnergyOrRng()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 10, width: 1, height: 1);
            PlaceGenerator(session, new CellCoord(0, 0), charges: 3);
            int before = session.State.Energy.Current;
            RandomState rngBefore = session.Random.State;

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.BoardFull));
            Assert.That(session.State.Energy.Current, Is.EqualTo(before));
            Assert.That(session.Random.State.State, Is.EqualTo(rngBefore.State));
            Assert.That(session.Random.State.Increment, Is.EqualTo(rngBefore.Increment));
            Assert.That(session.State.Board.GetItem(1).Generator.ChargesRemaining, Is.EqualTo(3));
        }

        [Test]
        public void TapGenerator_NotEnoughEnergy_RejectsWithoutSideEffects()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 0, width: 3, height: 1);
            PlaceGenerator(session, new CellCoord(0, 0), charges: 3);
            RandomState rngBefore = session.Random.State;

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.NotEnoughEnergy));
            Assert.That(session.State.Energy.Current, Is.EqualTo(0));
            Assert.That(session.Random.State.State, Is.EqualTo(rngBefore.State));
            Assert.That(session.State.Board.CountEmptyCells(), Is.EqualTo(2));
        }

        [Test]
        public void TapGenerator_SkipsLockedAndWebbedCells()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 5, width: 3, height: 1);
            PlaceGenerator(session, new CellCoord(0, 0), charges: 2);
            session.State.Board.SetLock(new CellCoord(1, 0), CellLock.Locked);
            // Cell 2 is the only open empty spawn target.

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(2, 0), out _), Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(1, 0)).IsEmpty, Is.True);
        }

        [Test]
        public void TapGenerator_WebbedGenerator_Rejects()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 5, width: 3, height: 1);
            PlaceGenerator(session, new CellCoord(0, 0), charges: 2, flags: ItemInstanceFlags.Webbed);

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.ItemNotMovable));
        }

        [Test]
        public void TapGenerator_EmptyCharges_StartsRecharge_ThenRefillsOnTick()
        {
            var clock = new ManualClock(10_000);
            GameSession session = CreateSession(clock, energy: 20, width: 4, height: 1, maxCharges: 1, rechargeSeconds: 60);
            int genId = PlaceGenerator(session, new CellCoord(0, 0), charges: 1);

            Assert.That(session.Execute(new TapGeneratorCommand(new CellCoord(0, 0))).Succeeded, Is.True);
            Assert.That(session.State.Board.GetItem(genId).Generator.ChargesRemaining, Is.EqualTo(0));
            Assert.That(
                session.State.Board.GetItem(genId).Generator.RechargeStartedUnixSeconds,
                Is.EqualTo(10_000L));

            Assert.That(
                session.Execute(new TapGeneratorCommand(new CellCoord(0, 0))).Failure,
                Is.EqualTo(CommandFailure.GeneratorRecharging));

            clock.Advance(60);
            session.Tick();
            Assert.That(session.State.Board.GetItem(genId).Generator.ChargesRemaining, Is.EqualTo(1));
            Assert.That(session.State.Board.GetItem(genId).Generator.RechargeStartedUnixSeconds, Is.EqualTo(0));
        }

        [Test]
        public void TapGenerator_WeightedDrop_UsesSessionRng()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(
                clock,
                energy: 10,
                width: 3,
                height: 1,
                drops: new[]
                {
                    new DropTableEntry("item_a_01", 1),
                    new DropTableEntry("item_a_02", 1)
                });
            PlaceGenerator(session, new CellCoord(0, 0), charges: 5);

            session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));
            session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance a), Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(2, 0), out ItemInstance b), Is.True);
            Assert.That(a.ItemId == "item_a_01" || a.ItemId == "item_a_02", Is.True);
            Assert.That(b.ItemId == "item_a_01" || b.ItemId == "item_a_02", Is.True);
        }

        [Test]
        public void TapGenerator_RandomSearch_PicksOpenCellWithSessionRng()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 5, width: 5, height: 1, search: EmptyCellSearch.Random);
            PlaceGenerator(session, new CellCoord(0, 0), charges: 2);
            session.State.Board.SetLock(new CellCoord(1, 0), CellLock.Locked);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(2, 0), ItemInstanceFlags.Webbed);

            // The drop is drawn first, then the cell among the two remaining open cells.
            var expected = new Pcg32Random(1UL);
            expected.NextWeighted(new[] { 1 });
            var expectedCell = new CellCoord(3 + expected.NextInt(0, 2), 0);

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.PrimaryCell, Is.EqualTo(expectedCell));
            Assert.That(session.Random.State.State, Is.EqualTo(expected.State.State));
        }

        [Test]
        public void TapGenerator_RandomSearch_BoardFull_RejectsWithoutRng()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 5, width: 2, height: 1, search: EmptyCellSearch.Random);
            PlaceGenerator(session, new CellCoord(0, 0), charges: 2);
            session.State.Board.SetLock(new CellCoord(1, 0), CellLock.Locked);
            RandomState rngBefore = session.Random.State;

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.BoardFull));
            Assert.That(session.Random.State.State, Is.EqualTo(rngBefore.State));
        }

        [Test]
        public void TapGenerator_WithoutInstanceState_StartsFullyCharged()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 5, width: 2, height: 1, maxCharges: 3);
            int genId = session.State.Board.PlaceNewItem("gen_item", new CellCoord(0, 0), ItemInstanceFlags.None);

            Assert.That(session.Execute(new TapGeneratorCommand(new CellCoord(0, 0))).Succeeded, Is.True);
            Assert.That(session.State.Board.GetItem(genId).Generator.ChargesRemaining, Is.EqualTo(2));
        }

        [Test]
        public void Recharge_StartedAtZero_StillRefills()
        {
            var clock = new ManualClock(0);
            GameSession session = CreateSession(clock, energy: 5, width: 2, height: 1, maxCharges: 1, rechargeSeconds: 30);
            int genId = PlaceGenerator(session, new CellCoord(0, 0), charges: 1);
            session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            clock.Advance(30);
            session.Tick();

            Assert.That(session.State.Board.GetItem(genId).Generator.ChargesRemaining, Is.EqualTo(1));
        }

        [Test]
        public void ContentDatabase_RejectsUnsupportedGeneratorDefinitions()
        {
            Assert.Throws<ArgumentException>(() => BuildContent(1, 30, null, kind: GeneratorKind.Auto));
            Assert.Throws<ArgumentException>(() => BuildContent(1, 30, null, search: (EmptyCellSearch)99));
            var overflow = new[] { new DropTableEntry("item_a_01", int.MaxValue), new DropTableEntry("item_a_02", 1) };
            Assert.Throws<ArgumentException>(() => BuildContent(1, 30, overflow));
        }

        private static int PlaceGenerator(
            GameSession session,
            CellCoord cell,
            int charges,
            ItemInstanceFlags flags = ItemInstanceFlags.None)
        {
            return session.State.Board.PlaceNewItem(
                "gen_item",
                cell,
                flags,
                new GeneratorInstanceState(charges));
        }

        private static GameSession CreateSession(
            ManualClock clock,
            int energy,
            int width,
            int height,
            int maxCharges = 5,
            int rechargeSeconds = 30,
            DropTableEntry[] drops = null,
            EmptyCellSearch search = EmptyCellSearch.SpiralNearest)
        {
            ContentDatabase content = BuildContent(maxCharges, rechargeSeconds, drops, search);
            var state = new GameState(
                new BoardState(width, height),
                new EnergyState(energy, clock.UtcNowUnixSeconds));
            return new GameSession(content, state, clock, new Pcg32Random(1UL));
        }

        private static ContentDatabase BuildContent(
            int maxCharges,
            int rechargeSeconds,
            DropTableEntry[] drops,
            EmptyCellSearch search = EmptyCellSearch.SpiralNearest,
            GeneratorKind kind = GeneratorKind.Tap)
        {
            DropTableEntry[] table = drops ?? new[] { new DropTableEntry("item_a_01", 1) };
            var generator = new GeneratorDefinition(
                "gen_a",
                kind,
                table,
                energyCost: 1,
                maxCharges: maxCharges,
                rechargeSeconds: rechargeSeconds,
                spawnSearch: search);

            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None),
                new ItemDefinition("item_a_02", "chain_a", 2, "n", "s", 0, ItemFlags.None),
                new ItemDefinition(
                    "gen_item",
                    "chain_gen",
                    1,
                    "n",
                    "s",
                    0,
                    ItemFlags.Generator,
                    generatorId: "gen_a")
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "n", new[] { "item_a_01", "item_a_02" }),
                new MergeChain("chain_gen", "n", new[] { "gen_item" })
            };
            return new ContentDatabase(items, chains, new EnergyConfig(100, 120, 1, false), new[] { generator });
        }
    }
}
