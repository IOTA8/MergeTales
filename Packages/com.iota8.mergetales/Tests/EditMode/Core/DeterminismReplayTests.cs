using System.Collections.Generic;
using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Events;
using MergeTales.Core.Random;
using MergeTales.Core.Replay;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class DeterminismReplayTests
    {
        [Test]
        public void RecordThenReplay_ProducesIdenticalBoardInstanceIdsAndPrng()
        {
            const ulong seed = 42UL;
            const long start = 1_700_000_000L;
            ContentDatabase content = BuildContent();

            var recordClock = new ManualClock(start);
            var recordState = new GameState(new BoardState(3, 1));
            var recordSession = new GameSession(content, recordState, recordClock, new Pcg32Random(seed));
            PlaceInitial(recordSession);

            var log = new ReplayLog(seed, 54UL, start, contentVersion: "test");
            recordSession.ReplayRecorder = new ReplayRecorder(log);

            var recordedEvents = new List<string>();
            SubscribeEventNames(recordSession, recordedEvents);

            recordClock.Advance(2);
            Assert.That(
                recordSession.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0))).Succeeded,
                Is.True);
            recordClock.Advance(5);
            Assert.That(
                recordSession.Execute(new DropCommand(new CellCoord(1, 0), new CellCoord(2, 0))).Succeeded,
                Is.True);

            log.FinalStateHash = StateHasher.Hash(recordSession.State);
            Assert.That(log.Commands.Count, Is.EqualTo(2));

            var replayClock = new ManualClock(start);
            var replayState = new GameState(new BoardState(3, 1));
            var replaySession = new GameSession(content, replayState, replayClock, new Pcg32Random(seed));
            PlaceInitial(replaySession);

            var replayedEvents = new List<string>();
            SubscribeEventNames(replaySession, replayedEvents);

            ReplayPlayer.Run(replaySession, log, replayClock);

            Assert.That(StateHasher.Hash(replaySession.State), Is.EqualTo(log.FinalStateHash));
            Assert.That(replaySession.State.CommandCounter, Is.EqualTo(recordSession.State.CommandCounter));
            Assert.That(replaySession.State.NextInstanceId, Is.EqualTo(recordSession.State.NextInstanceId));
            Assert.That(replaySession.State.Random.State, Is.EqualTo(recordSession.State.Random.State));
            Assert.That(replaySession.State.Random.Increment, Is.EqualTo(recordSession.State.Random.Increment));
            AssertBoardsEqual(recordSession.State.Board, replaySession.State.Board);
            Assert.That(replayedEvents, Is.EqualTo(recordedEvents));
        }

        [Test]
        public void MismatchedSeed_ProducesDetectableDivergence()
        {
            const long start = 1_700_000_000L;
            ContentDatabase content = BuildContent();

            var clock = new ManualClock(start);
            var state = new GameState(new BoardState(3, 1));
            var session = new GameSession(content, state, clock, new Pcg32Random(7UL));
            PlaceInitial(session);

            var log = new ReplayLog(7UL, 54UL, start);
            session.ReplayRecorder = new ReplayRecorder(log);
            Assert.That(
                session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0))).Succeeded,
                Is.True);
            log.FinalStateHash = StateHasher.Hash(session.State);

            var wrongClock = new ManualClock(start);
            var wrongState = new GameState(new BoardState(3, 1));
            // Same commands and board setup, wrong seed → PRNG snapshot (and hash) diverge.
            var wrongSession = new GameSession(content, wrongState, wrongClock, new Pcg32Random(999UL));
            PlaceInitial(wrongSession);
            ReplayPlayer.Run(wrongSession, log, wrongClock);

            Assert.That(StateHasher.Hash(wrongSession.State), Is.Not.EqualTo(log.FinalStateHash));
            Assert.That(wrongSession.State.Random.State, Is.Not.EqualTo(session.State.Random.State));
        }

        [Test]
        public void StateHash_MatchesClone()
        {
            var state = new GameState(new BoardState(2, 1), new Pcg32Random(1UL).State);
            state.Board.PlaceNewItem("item_a_02", new CellCoord(1, 0), ItemInstanceFlags.None);
            state.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            state.CommandCounter = 3;
            state.LastSeenUnixSeconds = 99;

            Assert.That(StateHasher.Hash(state.Clone()), Is.EqualTo(StateHasher.Hash(state)));
        }

        private static void PlaceInitial(GameSession session)
        {
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_02", new CellCoord(2, 0), ItemInstanceFlags.None);
            session.State.Random = session.Random.State;
        }

        private static void SubscribeEventNames(GameSession session, List<string> sink)
        {
            session.Events.Subscribe<ItemMovedEvent>(_ => sink.Add("ItemMoved"));
            session.Events.Subscribe<ItemMergedEvent>(_ => sink.Add("ItemMerged"));
            session.Events.Subscribe<ItemsSwappedEvent>(_ => sink.Add("ItemsSwapped"));
            session.Events.Subscribe<CellUnlockedEvent>(_ => sink.Add("CellUnlocked"));
            session.Events.Subscribe<CommandRejectedEvent>(_ => sink.Add("CommandRejected"));
        }

        private static void AssertBoardsEqual(BoardState expected, BoardState actual)
        {
            Assert.That(actual.Width, Is.EqualTo(expected.Width));
            Assert.That(actual.Height, Is.EqualTo(expected.Height));
            Assert.That(actual.NextInstanceId, Is.EqualTo(expected.NextInstanceId));
            for (int y = 0; y < expected.Height; y++)
            {
                for (int x = 0; x < expected.Width; x++)
                {
                    var c = new CellCoord(x, y);
                    Cell e = expected.GetCell(c);
                    Cell a = actual.GetCell(c);
                    Assert.That(a.Lock, Is.EqualTo(e.Lock), c.ToString());
                    Assert.That(a.ItemInstanceId, Is.EqualTo(e.ItemInstanceId), c.ToString());
                    if (e.ItemInstanceId == 0)
                    {
                        continue;
                    }

                    ItemInstance ei = expected.GetItem(e.ItemInstanceId);
                    ItemInstance ai = actual.GetItem(a.ItemInstanceId);
                    Assert.That(ai.ItemId, Is.EqualTo(ei.ItemId));
                    Assert.That(ai.Flags, Is.EqualTo(ei.Flags));
                }
            }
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
