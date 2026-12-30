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

namespace MergeTales.Tests.Headless
{
    public sealed class DeterminismReplayHeadlessTests
    {
        [Test]
        public void RecordThenReplay_MatchesBoardIdsPrngAndEvents()
        {
            const ulong seed = 42UL;
            const long start = 1_700_000_000L;
            ContentDatabase content = BuildContent();

            var recordClock = new ManualClock(start);
            var recordSession = new GameSession(
                content,
                new GameState(new BoardState(3, 1)),
                recordClock,
                new Pcg32Random(seed));
            PlaceInitial(recordSession);

            var log = new ReplayLog(seed, 54UL, start);
            recordSession.ReplayRecorder = new ReplayRecorder(log);
            var recordedEvents = new List<string>();
            Subscribe(recordSession, recordedEvents);

            recordClock.Advance(2);
            Assert.That(
                recordSession.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0))).Succeeded,
                Is.True);
            recordClock.Advance(5);
            Assert.That(
                recordSession.Execute(new DropCommand(new CellCoord(1, 0), new CellCoord(2, 0))).Succeeded,
                Is.True);

            log.FinalStateHash = StateHasher.Hash(recordSession.State);

            var replayClock = new ManualClock(start);
            var replaySession = new GameSession(
                content,
                new GameState(new BoardState(3, 1)),
                replayClock,
                new Pcg32Random(seed));
            PlaceInitial(replaySession);
            var replayedEvents = new List<string>();
            Subscribe(replaySession, replayedEvents);

            ReplayPlayer.Run(replaySession, log, replayClock);

            Assert.That(StateHasher.Hash(replaySession.State), Is.EqualTo(log.FinalStateHash));
            Assert.That(replaySession.State.NextInstanceId, Is.EqualTo(recordSession.State.NextInstanceId));
            Assert.That(replaySession.State.Random.State, Is.EqualTo(recordSession.State.Random.State));
            Assert.That(replayedEvents, Is.EqualTo(recordedEvents));
        }

        [Test]
        public void MismatchedSeed_DivergesOnStateHash()
        {
            const long start = 1_700_000_000L;
            ContentDatabase content = BuildContent();

            var clock = new ManualClock(start);
            var session = new GameSession(
                content,
                new GameState(new BoardState(3, 1)),
                clock,
                new Pcg32Random(7UL));
            PlaceInitial(session);

            var log = new ReplayLog(7UL, 54UL, start);
            session.ReplayRecorder = new ReplayRecorder(log);
            Assert.That(
                session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0))).Succeeded,
                Is.True);
            log.FinalStateHash = StateHasher.Hash(session.State);

            var wrongClock = new ManualClock(start);
            var wrongSession = new GameSession(
                content,
                new GameState(new BoardState(3, 1)),
                wrongClock,
                new Pcg32Random(999UL));
            PlaceInitial(wrongSession);
            ReplayPlayer.Run(wrongSession, log, wrongClock);

            Assert.That(StateHasher.Hash(wrongSession.State), Is.Not.EqualTo(log.FinalStateHash));
        }

        private static void PlaceInitial(GameSession session)
        {
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.None);
            session.State.Board.PlaceNewItem("item_a_02", new CellCoord(2, 0), ItemInstanceFlags.None);
            session.State.Random = session.Random.State;
        }

        private static void Subscribe(GameSession session, List<string> sink)
        {
            session.Events.Subscribe<ItemMovedEvent>(_ => sink.Add("ItemMoved"));
            session.Events.Subscribe<ItemMergedEvent>(_ => sink.Add("ItemMerged"));
            session.Events.Subscribe<ItemsSwappedEvent>(_ => sink.Add("ItemsSwapped"));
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
