using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Energy;
using MergeTales.Core.Generators;
using MergeTales.Core.Random;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Headless
{
    /// <summary>Headless coverage for tap generators (spec 5.5 / 6.5).</summary>
    public sealed class GeneratorHeadlessTests
    {
        [Test]
        public void TapGenerator_BoardFull_RejectsAndDoesNotSpendEnergy()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 10, width: 1, height: 1);
            session.State.Board.PlaceNewItem(
                "gen_item",
                new CellCoord(0, 0),
                ItemInstanceFlags.None,
                new GeneratorInstanceState(3));
            int before = session.State.Energy.Current;
            RandomState rngBefore = session.Random.State;

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.BoardFull));
            Assert.That(session.State.Energy.Current, Is.EqualTo(before));
            Assert.That(session.Random.State.State, Is.EqualTo(rngBefore.State));
        }

        [Test]
        public void TapGenerator_SpawnsIntoNearestOpenEmptyCell()
        {
            var clock = new ManualClock(1_000);
            GameSession session = CreateSession(clock, energy: 5, width: 3, height: 1);
            session.State.Board.PlaceNewItem(
                "gen_item",
                new CellCoord(0, 0),
                ItemInstanceFlags.None,
                new GeneratorInstanceState(2));

            CommandResult result = session.Execute(new TapGeneratorCommand(new CellCoord(0, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance drop), Is.True);
            Assert.That(drop.ItemId, Is.EqualTo("item_a_01"));
            Assert.That(session.State.Energy.Current, Is.EqualTo(4));
        }

        private static GameSession CreateSession(ManualClock clock, int energy, int width, int height)
        {
            var generator = new GeneratorDefinition(
                "gen_a",
                GeneratorKind.Tap,
                new[] { new DropTableEntry("item_a_01", 1) },
                energyCost: 1,
                maxCharges: 5,
                rechargeSeconds: 30);
            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None),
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
                new MergeChain("chain_a", "n", new[] { "item_a_01" }),
                new MergeChain("chain_gen", "n", new[] { "gen_item" })
            };
            var content = new ContentDatabase(
                items,
                chains,
                new EnergyConfig(100, 120, 1, false),
                new[] { generator });
            var state = new GameState(
                new BoardState(width, height),
                new EnergyState(energy, clock.UtcNowUnixSeconds));
            return new GameSession(content, state, clock, new Pcg32Random(1UL));
        }
    }
}
