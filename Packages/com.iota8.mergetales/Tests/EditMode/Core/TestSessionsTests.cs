using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class TestSessionsTests
    {
        [Test]
        public void NewSession_DefaultBoard_IsSevenByNineWithManualClock()
        {
            GameSession session = TestSessions.NewSession(seed: 42UL);

            Assert.That(session.State.Board.Width, Is.EqualTo(7));
            Assert.That(session.State.Board.Height, Is.EqualTo(9));
            Assert.That(session.Clock, Is.InstanceOf<ManualClock>());
            Assert.That(session.Clock.UtcNowUnixSeconds, Is.EqualTo(0L));
            Assert.That(session.Content.TryGetItem("item_a_03", out _), Is.True);
        }

        [Test]
        public void NewSession_NonSquareBoard_UsesRequestedSize()
        {
            GameSession session = TestSessions.NewSession(width: 3, height: 5, seed: 1UL);
            Assert.That(session.State.Board.CellCount, Is.EqualTo(15));
        }

        [Test]
        public void WithBoard_ParsesItemsLocksAndWebbedCells()
        {
            GameSession session = TestSessions.WithBoard(
                new[]
                {
                    "item_a_01 W:item_a_01 .",
                    "L:item_a_02 #         F"
                },
                seed: 7UL);

            Assert.That(session.State.Board.Width, Is.EqualTo(3));
            Assert.That(session.State.Board.Height, Is.EqualTo(2));
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance open), Is.True);
            Assert.That(open.ItemId, Is.EqualTo("item_a_01"));
            Assert.That(open.IsWebbed, Is.False);

            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance webbed), Is.True);
            Assert.That(webbed.IsWebbed, Is.True);

            Assert.That(session.State.Board.GetCell(new CellCoord(0, 1)).Lock, Is.EqualTo(CellLock.Locked));
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(0, 1), out ItemInstance locked), Is.True);
            Assert.That(locked.ItemId, Is.EqualTo("item_a_02"));

            Assert.That(session.State.Board.GetCell(new CellCoord(1, 1)).Lock, Is.EqualTo(CellLock.Blocked));
            Assert.That(session.State.Board.GetCell(new CellCoord(2, 1)).Lock, Is.EqualTo(CellLock.Fogged));
        }

        [Test]
        public void BuildChainContent_MarksMaxTierOnLastItem()
        {
            var content = TestSessions.BuildChainContent(tierCount: 4);
            Assert.That(content.TryGetItem("item_a_04", out var max), Is.True);
            Assert.That((max.Flags & MergeTales.Core.Chains.ItemFlags.MaxTier) != 0, Is.True);
            Assert.That(content.TryGetNextTier("item_a_04", out _), Is.False);
        }
    }
}
