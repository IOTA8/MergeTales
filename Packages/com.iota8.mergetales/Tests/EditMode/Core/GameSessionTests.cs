using System;
using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Events;
using MergeTales.Core.Random;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class GameSessionTests
    {
        [Test]
        public void Constructor_StoresClockAndRandom()
        {
            ContentDatabase content = BuildContent();
            var clock = new ManualClock(1_000);
            var random = new Pcg32Random(1UL);
            GameSession session = new GameSession(content, GameState.NewEmptyBoard(2, 2), clock, random);

            Assert.That(session.Clock, Is.SameAs(clock));
            Assert.That(session.Random, Is.SameAs(random));
            Assert.That(session.Content, Is.SameAs(content));
            Assert.That(session.Events, Is.Not.Null);
            Assert.That(session.IsDirty, Is.False);
        }

        [Test]
        public void Execute_UnhandledCommand_RejectsAndPublishes()
        {
            GameSession session = CreateSession();
            CommandFailure? seen = null;
            session.Events.Subscribe<CommandRejectedEvent>(e => seen = e.Reason);

            CommandResult result = session.Execute(new UndoCommand());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Failure, Is.EqualTo(CommandFailure.UnknownContent));
            Assert.That(seen, Is.EqualTo(CommandFailure.UnknownContent));
        }

        [Test]
        public void Execute_Reentrancy_Throws()
        {
            GameSession session = CreateSession();
            Exception inner = null;
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.Events.Subscribe<ItemMovedEvent>(_ =>
            {
                try
                {
                    session.Execute(new UndoCommand());
                }
                catch (Exception ex)
                {
                    inner = ex;
                }
            });

            session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            // EventBus catches handler exceptions; re-entrancy still throws when the handler runs.
            Assert.That(inner, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void Tick_DoesNotThrow()
        {
            GameSession session = CreateSession();
            Assert.That(() => session.Tick(), Throws.Nothing);
        }

        private static GameSession CreateSession()
        {
            return new GameSession(
                BuildContent(),
                GameState.NewEmptyBoard(2, 2),
                new ManualClock(0),
                new Pcg32Random(1UL));
        }

        private static ContentDatabase BuildContent()
        {
            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "n", new[] { "item_a_01" })
            };
            return new ContentDatabase(items, chains);
        }
    }
}
