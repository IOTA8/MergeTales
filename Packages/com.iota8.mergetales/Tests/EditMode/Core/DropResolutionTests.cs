using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Commands;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    /// <summary>One assertion set per row of the spec 6.4 drop table (plus source-side D8 rejects).</summary>
    public sealed class DropResolutionTests
    {
        [Test]
        public void Drop_SameCell_RejectsSilentlyWithoutEventsOrMutation()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(0, 0), CommandFailure.InvalidCell, expectRejectedEvent: false);
        }

        [Test]
        public void Drop_OutOfBounds_RejectsInvalidCell()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 ." });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(2, 0), CommandFailure.InvalidCell);
        }

        [Test]
        public void Drop_BlockedTarget_RejectsInvalidCell()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 #" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.InvalidCell);
        }

        [Test]
        public void Drop_EmptyOpenTarget_Moves()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 ." });
            session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance before);
            EventProbe probe = EventProbe.Attach(session);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance moved), Is.True);
            Assert.That(moved.InstanceId, Is.EqualTo(before.InstanceId));
            Assert.That(probe.Moved, Is.EqualTo(1));
            Assert.That(probe.Merged + probe.Swapped, Is.EqualTo(0));
            Assert.That(session.IsDirty, Is.True);
            probe.Dispose();
        }

        [Test]
        public void Drop_TwoSameTiers_MergesIntoNextTier()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 item_a_01" });
            EventProbe probe = EventProbe.Attach(session);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance merged), Is.True);
            Assert.That(merged.ItemId, Is.EqualTo("item_a_02"));
            Assert.That(probe.Merged, Is.EqualTo(1));
            probe.Dispose();
        }

        [Test]
        public void Drop_MaxTierIdentical_Swaps()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_03 item_a_03" });
            session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance from);
            session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance to);
            EventProbe probe = EventProbe.Attach(session);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True, "D3: max-tier identical items swap");
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance left), Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance right), Is.True);
            Assert.That(left.InstanceId, Is.EqualTo(to.InstanceId));
            Assert.That(right.InstanceId, Is.EqualTo(from.InstanceId));
            Assert.That(probe.Swapped, Is.EqualTo(1));
            Assert.That(probe.Merged, Is.EqualTo(0));
            probe.Dispose();
        }

        [Test]
        public void Drop_DifferentItems_Swaps()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 item_a_02" });
            session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance a);
            session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance b);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(0, 0), out ItemInstance left), Is.True);
            Assert.That(left.InstanceId, Is.EqualTo(b.InstanceId));
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance right), Is.True);
            Assert.That(right.InstanceId, Is.EqualTo(a.InstanceId));
        }

        [Test]
        public void Drop_OntoWebbedMatching_MergesAndClearsWeb()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 W:item_a_01" });

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance merged), Is.True);
            Assert.That(merged.ItemId, Is.EqualTo("item_a_02"));
            Assert.That(merged.IsWebbed, Is.False);
        }

        [Test]
        public void Drop_OntoWebbedMaxTierMatching_MergesAndClearsWeb()
        {
            // Spec 6.4: matching webbed target merges (frees web). At max tier the result stays max tier.
            GameSession session = TestSessions.WithBoard(new[] { "item_a_03 W:item_a_03" });

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.TryGetItemAt(new CellCoord(1, 0), out ItemInstance freed), Is.True);
            Assert.That(freed.ItemId, Is.EqualTo("item_a_03"));
            Assert.That(freed.IsWebbed, Is.False);
            Assert.That(session.State.Board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.True);
        }

        [Test]
        public void Drop_LockedOccupiedTarget_RejectsCellLocked()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 L:item_a_01" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.CellLocked);
        }

        [Test]
        public void Drop_LockedEmptyTarget_RejectsCellLocked()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 L" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.CellLocked);
        }

        [Test]
        public void Drop_FoggedTarget_RejectsCellLocked()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 F" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.CellLocked);
        }

        [Test]
        public void Drop_WebbedSource_RejectsItemNotMovable()
        {
            GameSession session = TestSessions.WithBoard(new[] { "W:item_a_01 ." });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.ItemNotMovable);
        }

        [Test]
        public void Drop_LockedSource_RejectsCellLocked()
        {
            GameSession session = TestSessions.WithBoard(new[] { "L:item_a_01 ." });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.CellLocked);
        }

        [Test]
        public void Drop_SourceEmpty_RejectsSourceEmpty()
        {
            GameSession session = TestSessions.WithBoard(new[] { ". item_a_01" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.SourceEmpty);
        }

        [Test]
        public void Drop_DifferentItemOntoWebbed_RejectsItemNotMovable()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 W:item_a_02" });
            AssertRejected(session, new CellCoord(0, 0), new CellCoord(1, 0), CommandFailure.ItemNotMovable);
        }

        [Test]
        public void Drop_Merge_UnlocksAdjacentLockedCells()
        {
            GameSession session = TestSessions.WithBoard(new[] { "item_a_01 item_a_01 L:item_a_02" });
            EventProbe probe = EventProbe.Attach(session);

            CommandResult result = session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Board.GetCell(new CellCoord(2, 0)).Lock, Is.EqualTo(CellLock.Open));
            Assert.That(probe.Unlocked, Is.EqualTo(1));
            probe.Dispose();
        }

        private static void AssertRejected(
            GameSession session,
            CellCoord from,
            CellCoord to,
            CommandFailure failure,
            bool expectRejectedEvent = true)
        {
            SessionSnapshot snap = SessionSnapshot.Capture(session);
            EventProbe probe = EventProbe.Attach(session);

            CommandResult result = session.Execute(new DropCommand(from, to));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Failure, Is.EqualTo(failure));
            snap.AssertUnchanged(session, "rejected drop must not mutate board/PRNG");
            probe.AssertNoMutationEvents("rejected drop");
            Assert.That(probe.Rejected, Is.EqualTo(expectRejectedEvent ? 1 : 0));
            probe.Dispose();
        }
    }
}
