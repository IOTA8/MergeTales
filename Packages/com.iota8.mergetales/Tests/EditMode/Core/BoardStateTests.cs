using MergeTales.Core.Board;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class BoardStateTests
    {
        [Test]
        public void PlaceNewItem_AllocatesMonotonicIds()
        {
            var board = new BoardState(3, 2);
            Assert.That(board.NextInstanceId, Is.EqualTo(1));

            int first = Place(board, "item_a_01", new CellCoord(0, 0));
            int second = Place(board, "item_a_02", new CellCoord(1, 0));
            int third = Place(board, "item_a_01", new CellCoord(2, 0));

            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(2));
            Assert.That(third, Is.EqualTo(3));
            Assert.That(board.NextInstanceId, Is.EqualTo(4));

            board.RemoveItem(new CellCoord(1, 0));
            int afterRemove = Place(board, "item_a_03", new CellCoord(1, 0));
            Assert.That(afterRemove, Is.EqualTo(4), "Instance ids are never reused after remove.");
            Assert.That(board.NextInstanceId, Is.EqualTo(5));
        }

        [Test]
        public void PlaceMoveRemove_UpdatesCellsAndLookups()
        {
            var board = new BoardState(3, 2);
            int id = Place(board, "item_a_01", new CellCoord(0, 0));

            Assert.That(board.GetCell(new CellCoord(0, 0)).ItemInstanceId, Is.EqualTo(id));
            Assert.That(board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance item), Is.True);
            Assert.That(item.ItemId, Is.EqualTo("item_a_01"));
            Assert.That(item.Location, Is.EqualTo(ItemLocation.Board));

            board.MoveItem(new CellCoord(0, 0), new CellCoord(2, 1));
            Assert.That(board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(board.TryGetItemAt(new CellCoord(2, 1), out item), Is.True);
            Assert.That(item.InstanceId, Is.EqualTo(id));

            board.RemoveItem(new CellCoord(2, 1));
            Assert.That(board.GetCell(new CellCoord(2, 1)).IsEmpty, Is.True);
            Assert.That(board.GetItem(id), Is.Null);
        }

        [Test]
        public void SwapItems_ExchangesOccupiedCells()
        {
            var board = new BoardState(2, 1);
            int a = Place(board, "item_a_01", new CellCoord(0, 0));
            int b = Place(board, "item_a_02", new CellCoord(1, 0));

            board.SwapItems(new CellCoord(0, 0), new CellCoord(1, 0));

            Assert.That(board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance left), Is.True);
            Assert.That(board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance right), Is.True);
            Assert.That(left.InstanceId, Is.EqualTo(b));
            Assert.That(right.InstanceId, Is.EqualTo(a));
            Assert.That(left.ItemId, Is.EqualTo("item_a_02"));
            Assert.That(right.ItemId, Is.EqualTo("item_a_01"));
        }

        [Test]
        public void LockedAndWebbed_AreStoredAsData()
        {
            var board = new BoardState(2, 1);
            board.SetLock(new CellCoord(0, 0), CellLock.Locked);
            int id = Place(board, "item_a_01", new CellCoord(1, 0), ItemInstanceFlags.Webbed);

            Assert.That(board.GetCell(new CellCoord(0, 0)).Lock, Is.EqualTo(CellLock.Locked));
            Assert.That(board.GetItem(id).IsWebbed, Is.True);
            Assert.That((board.GetItem(id).Flags & ItemInstanceFlags.Webbed) != 0, Is.True);
        }

        [Test]
        public void CountEmptyCells_IgnoresBlocked()
        {
            var board = new BoardState(2, 1);
            board.SetLock(new CellCoord(1, 0), CellLock.Blocked);
            Place(board, "item_a_01", new CellCoord(0, 0));
            Assert.That(board.CountEmptyCells(), Is.EqualTo(0));
        }

        private static int Place(
            BoardState board,
            string itemId,
            CellCoord coord,
            ItemInstanceFlags flags = ItemInstanceFlags.None)
        {
            return board.PlaceNewItem(itemId, coord, flags);
        }
    }
}
