using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using NUnit.Framework;

namespace MergeTales.Tests.Headless
{
    /// <summary>
    /// Headless smoke coverage for the public C2a content model and C2b board
    /// state currently on main. Uses only public APIs (no InternalsVisibleTo).
    /// </summary>
    public sealed class CorePublicApiSmokeTests
    {
        [Test]
        public void ContentId_AcceptsStableSnakeCaseIds()
        {
            Assert.That(ContentId.IsValid("item_a_01"), Is.True);
            Assert.That(ContentId.IsValid("Item_A"), Is.False);
            Assert.That(ContentId.IsValid(null), Is.False);
        }

        [Test]
        public void CellCoord_IndexRoundTrip_PreservesCoordinates()
        {
            var coord = new CellCoord(3, 5);
            int index = coord.ToIndex(7);
            Assert.That(index, Is.EqualTo(38));
            Assert.That(CellCoord.FromIndex(index, 7), Is.EqualTo(coord));
        }

        [Test]
        public void ContentDatabase_LooksUpItemAndMarksMaxTier()
        {
            ContentDatabase db = BuildSampleDatabase();

            Assert.That(db.TryGetItem("item_a_02", out ItemDefinition item), Is.True);
            Assert.That(item.Id, Is.EqualTo("item_a_02"));
            Assert.That(item.Tier, Is.EqualTo(2));

            Assert.That(db.TryGetNextTier("item_a_01", out string next), Is.True);
            Assert.That(next, Is.EqualTo("item_a_02"));

            Assert.That(db.TryGetItem("item_a_03", out ItemDefinition max), Is.True);
            Assert.That((max.Flags & ItemFlags.MaxTier) != 0, Is.True);
            Assert.That(db.TryGetNextTier("item_a_03", out next), Is.False);
        }

        [Test]
        public void BoardState_EmptyBoard_ReportsSizeAndEmptyCells()
        {
            var board = new BoardState(7, 9);

            Assert.That(board.Width, Is.EqualTo(7));
            Assert.That(board.Height, Is.EqualTo(9));
            Assert.That(board.CellCount, Is.EqualTo(63));
            Assert.That(board.CountEmptyCells(), Is.EqualTo(63));
            Assert.That(board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(board.GetCell(new CellCoord(0, 0)).Lock, Is.EqualTo(CellLock.Open));
            Assert.That(board.IsInBounds(new CellCoord(6, 8)), Is.True);
            Assert.That(board.IsInBounds(new CellCoord(7, 0)), Is.False);
        }

        private static ContentDatabase BuildSampleDatabase()
        {
            var items = new[]
            {
                MakeItem("item_a_01", 1),
                MakeItem("item_a_02", 2),
                MakeItem("item_a_03", 3)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "chain.a", new[] { "item_a_01", "item_a_02", "item_a_03" })
            };
            return new ContentDatabase(items, chains);
        }

        private static ItemDefinition MakeItem(string id, int tier)
        {
            return new ItemDefinition(id, "chain_a", tier, "item." + id + ".name", "sprite." + id, 0, ItemFlags.None);
        }
    }
}
