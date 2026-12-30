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
    public sealed class DropResolutionTests
    {
        [Test]
        public void Drop_EmptyOpenTarget_Moves()
        {
            GameSession session = CreateSession(2, 1);
            int id = session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance item), Is.True);
            Assert.That(item.InstanceId, Is.EqualTo(id));
            Assert.That(session.IsDirty, Is.True);
        }

        [Test]
        public void Drop_TwoSameTiers_MergesIntoNextTier()
        {
            GameSession session = CreateSession(3, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.None);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance merged), Is.True);
            Assert.That(merged.ItemId, Is.EqualTo("item_a_02"));
        }

        [Test]
        public void Drop_MaxTierIdentical_Swaps()
        {
            GameSession session = CreateSession(2, 1);
            int fromId = session.State.Board.PlaceNewItem("item_a_03", new CellCoord(0, 0), ItemInstanceFlags.None);
            int toId = session.State.Board.PlaceNewItem("item_a_03", new CellCoord(1, 0), ItemInstanceFlags.None);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True, "D3: max-tier identical items swap");
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance left), Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance right), Is.True);
            Assert.That(left.InstanceId, Is.EqualTo(toId));
            Assert.That(right.InstanceId, Is.EqualTo(fromId));
        }

        [Test]
        public void Drop_DifferentItems_Swaps()
        {
            GameSession session = CreateSession(2, 1);
            int a = session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            int b = session.State.Board.PlaceNewItem("item_a_02", new CellCoord(1, 0), ItemInstanceFlags.None);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetItem(a).ItemId, Is.EqualTo("item_a_01"));
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance left), Is.True);
            Assert.That(left.InstanceId, Is.EqualTo(b));
        }

        [Test]
        public void Drop_OntoWebbedMatching_MergesAndClearsWeb()
        {
            GameSession session = CreateSession(2, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.Webbed);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance merged), Is.True);
            Assert.That(merged.ItemId, Is.EqualTo("item_a_02"));
            Assert.That(merged.IsWebbed, Is.False);
        }

        [Test]
        public void Drop_LockedTarget_Rejects()
        {
            GameSession session = CreateSession(2, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.SetLock(new CellCoord(1, 0), CellLock.Locked);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.None);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.CellLocked));
        }

        [Test]
        public void Drop_WebbedSource_Rejects()
        {
            GameSession session = CreateSession(2, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.Webbed);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.ItemNotMovable));
        }

        [Test]
        public void Drop_BlockedTarget_RejectsInvalidCell()
        {
            GameSession session = CreateSession(2, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.SetLock(new CellCoord(1, 0), CellLock.Blocked);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.InvalidCell));
        }

        [Test]
        public void Drop_Merge_UnlocksAdjacentLockedCells()
        {
            GameSession session = CreateSession(3, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.None);
            session.State.Board.SetLock(new CellCoord(2, 0), CellLock.Locked);
            session.State.Board.PlaceNewItem("item_a_02", new CellCoord(2, 0), ItemInstanceFlags.None);

            int unlocked = 0;
            session.Events.Subscribe<CellUnlockedEvent>(_ => unlocked++);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(2, 0)).Lock, Is.EqualTo(CellLock.Open));
            Assert.That(unlocked, Is.EqualTo(1));
        }

        [Test]
        public void Drop_SameCell_RejectsSilentlyWithoutRejectedEvent()
        {
            GameSession session = CreateSession(1, 1);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            int rejected = 0;
            session.Events.Subscribe<CommandRejectedEvent>(_ => rejected++);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(0, 0)));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(rejected, Is.EqualTo(0));
        }

        private static GameSession CreateSession(int width, int height)
        {
            ContentDatabase content = BuildContent();
            var state = new GameState(new BoardState(width, height));
            return new GameSession(content, state, new ManualClock(0), new Pcg32Random(1UL));
        }

        private static ContentDatabase BuildContent()
        {
            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None),
                new ItemDefinition("item_a_02", "chain_a", 2, "n", "s", 0, ItemFlags.None),
                new ItemDefinition("item_a_03", "chain_a", 3, "n", "s", 0, ItemFlags.None)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "n", new[] { "item_a_01", "item_a_02", "item_a_03" })
            };
            return new ContentDatabase(items, chains);
        }
    }
}
