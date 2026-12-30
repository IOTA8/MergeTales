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
        private const long Start = 1_700_000_000L;
        private const ulong Seed = 42UL;

        [Test]
        public void RecordThenReplay_ReproducesBoardIdsPrngAndEvents()
        {
            GameSession recorded = Record(out GameState initial, out ReplayLog log);

            GameSession replayed = CreateSession(initial.Clone(), log.Seed);
            ReplayResult result = ReplayPlayer.Run(replayed, log);

            Assert.That(result.Matched, Is.True, result.Detail);
            Assert.That(StateHasher.Hash(replayed.State), Is.EqualTo(StateHasher.Hash(recorded.State)));
            Assert.That(replayed.State.NextInstanceId, Is.EqualTo(recorded.State.NextInstanceId));
            Assert.That(replayed.State.CommandCounter, Is.EqualTo(recorded.State.CommandCounter));
            Assert.That(replayed.State.LastSeenUnixSeconds, Is.EqualTo(Start + 9));
            Assert.That(recorded.Random.State, Is.Not.EqualTo(new Pcg32Random(Seed).State));
            Assert.That(replayed.Random.State, Is.EqualTo(recorded.Random.State));
            Assert.That(replayed.State.Random, Is.EqualTo(recorded.State.Random));

            for (int i = 0; i < recorded.State.Board.CellCount; i++)
            {
                CellCoord c = CellCoord.FromIndex(i, recorded.State.Board.Width);
                Cell expected = recorded.State.Board.GetCell(c);
                Assert.That(replayed.State.Board.GetCell(c), Is.EqualTo(expected));
                if (!expected.IsEmpty)
                {
                    Assert.That(
                        replayed.State.Board.GetItem(expected.ItemInstanceId).ItemId,
                        Is.EqualTo(recorded.State.Board.GetItem(expected.ItemInstanceId).ItemId));
                }
            }
        }

        [Test]
        public void Recording_StoresClockOffsetsOutcomesAndEvents()
        {
            Record(out _, out ReplayLog log);

            Assert.That(log.Seed, Is.EqualTo(Seed));
            Assert.That(log.StartUnixSeconds, Is.EqualTo(Start));
            Assert.That(log.Commands.Count, Is.EqualTo(4));
            ReplayCommandEntry merge = log.Commands[1];
            Assert.That(merge.CommandName, Is.EqualTo("drop"));
            Assert.That(merge.TimeOffsetSeconds, Is.EqualTo(5));
            Assert.That(merge.Args.ReadCell("to"), Is.EqualTo(new CellCoord(1, 0)));
            Assert.That(merge.Events.Count, Is.EqualTo(2));
            Assert.That(merge.Events[0], Does.StartWith("ItemMergedEvent(").And.Contain("ResultItemId=item_a_02"));
            Assert.That(merge.Events[1], Does.StartWith("CellUnlockedEvent("));
            Assert.That(log.Commands[2].Failure, Is.EqualTo(CommandFailure.SourceEmpty));
        }

        [Test]
        public void Replay_MismatchedSeed_Diverges()
        {
            Record(out GameState initial, out ReplayLog log);

            ReplayResult result = ReplayPlayer.Run(CreateSession(initial.Clone(), Seed + 1), log);

            Assert.That(result.Matched, Is.False);
            Assert.That(result.Divergence, Is.EqualTo(ReplayDivergence.PreStateMismatch));
            Assert.That(result.CommandIndex, Is.EqualTo(0));
        }

        [Test]
        public void Replay_MismatchedSeedWithoutPreHashes_DivergesOnEvents()
        {
            Record(out GameState initial, out ReplayLog log);
            ReplayLog stripped = Copy(log, keepPreHashes: false);

            ReplayResult result = ReplayPlayer.Run(CreateSession(initial.Clone(), Seed + 1), stripped);

            Assert.That(result.Divergence, Is.EqualTo(ReplayDivergence.EventMismatch));
        }

        [Test]
        public void Replay_FreshSession_MatchesAndLeavesInitialStateUntouched()
        {
            GameState initial = InitialState();
            var session = new GameSession(BuildContent(), initial.Clone(), new ManualClock(Start), new Pcg32Random(Seed));
            ReplayLog log = ReplayRecorder.Start(session, Seed).Log;
            session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));

            ReplayResult result = ReplayPlayer.Replay(log, BuildContent(), initial);

            Assert.That(result.Matched, Is.True, result.Detail);
            Assert.That(result.Session, Is.Not.SameAs(session));
            Assert.That(initial.Board.GetCell(new CellCoord(0, 0)).IsEmpty, Is.False);
        }

        [Test]
        public void Replay_TamperedLog_ReportsDivergenceKind()
        {
            Record(out GameState initial, out ReplayLog log);

            ReplayLog badFinal = Copy(log, keepPreHashes: true);
            badFinal.FinalStateHash ^= 1u;
            Assert.That(Run(initial, badFinal), Is.EqualTo(ReplayDivergence.FinalStateMismatch));

            var badOutcome = new ReplayLog(Seed, Start);
            badOutcome.Add(new ReplayCommandEntry(0, "drop", log.Commands[1].Args, failure: CommandFailure.CellLocked));
            Assert.That(Run(initial, badOutcome), Is.EqualTo(ReplayDivergence.OutcomeMismatch));

            Assert.That(Run(initial, Single("nope")), Is.EqualTo(ReplayDivergence.UnknownCommand));
            Assert.That(Run(initial, Single("drop")), Is.EqualTo(ReplayDivergence.InvalidArguments));
            Assert.That(Run(initial, new ReplayLog(Seed, Start, replayVersion: 99)), Is.EqualTo(ReplayDivergence.UnsupportedVersion));
        }

        [Test]
        public void Hash_IgnoresTickCadence()
        {
            var a = CreateSession(InitialState(), Seed);
            var b = CreateSession(InitialState(), Seed);
            var drop = new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0));
            ((ManualClock)a.Clock).Advance(10);
            a.Execute(drop);
            for (int i = 0; i < 10; i++)
            {
                ((ManualClock)b.Clock).Advance(1);
                b.Tick();
            }

            b.Execute(drop);
            ((ManualClock)b.Clock).Advance(30);
            b.Tick();

            Assert.That(StateHasher.Hash(b.State), Is.EqualTo(StateHasher.Hash(a.State)));
        }

        [Test]
        public void Clone_IsIndependentAndHashesEqual()
        {
            GameState state = InitialState();
            state.CommandCounter = 3;
            GameState clone = state.Clone();
            Assert.That(StateHasher.Hash(clone), Is.EqualTo(StateHasher.Hash(state)));

            clone.Board.GetItem(1).Flags = ItemInstanceFlags.Webbed;
            Assert.That(state.Board.GetItem(1).IsWebbed, Is.False);
            Assert.That(StateHasher.Hash(clone), Is.Not.EqualTo(StateHasher.Hash(state)));
        }

        [Test]
        public void Start_WrongSeed_Throws()
        {
            GameSession session = CreateSession(InitialState(), Seed);
            Assert.That(() => ReplayRecorder.Start(session, Seed + 1), Throws.ArgumentException);
        }

        private static GameSession Record(out GameState initial, out ReplayLog log)
        {
            initial = InitialState();
            GameSession session = CreateSession(initial.Clone(), Seed);
            var clock = (ManualClock)session.Clock;
            log = ReplayRecorder.Start(session, Seed).Log;

            session.Execute(new SpawnTestCommand(2));
            clock.Advance(5);
            session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));
            clock.Advance(2);
            session.Execute(new DropCommand(new CellCoord(0, 0), new CellCoord(1, 0)));
            clock.Advance(2);
            session.Execute(new SpawnTestCommand(1));
            return session;
        }

        private static ReplayDivergence Run(GameState initial, ReplayLog log)
        {
            return ReplayPlayer.Run(CreateSession(initial.Clone(), Seed), log).Divergence;
        }

        private static ReplayLog Single(string name)
        {
            var log = new ReplayLog(Seed, Start);
            log.Add(new ReplayCommandEntry(0, name, new ReplayArgs()));
            return log;
        }

        private static ReplayLog Copy(ReplayLog log, bool keepPreHashes)
        {
            var copy = new ReplayLog(log.Seed, log.StartUnixSeconds) { FinalStateHash = log.FinalStateHash };
            foreach (ReplayCommandEntry e in log.Commands)
            {
                copy.Add(new ReplayCommandEntry(
                    e.TimeOffsetSeconds, e.CommandName, e.Args, keepPreHashes ? e.PreStateHash : null, e.Failure, e.Events));
            }

            return copy;
        }

        private static GameState InitialState()
        {
            var board = new BoardState(4, 2);
            board.PlaceNewItem("item_a_01", new CellCoord(0, 0), ItemInstanceFlags.None);
            board.PlaceNewItem("item_a_01", new CellCoord(1, 0), ItemInstanceFlags.None);
            board.SetLock(new CellCoord(2, 0), CellLock.Locked);
            return new GameState(board);
        }

        private static GameSession CreateSession(GameState state, ulong seed)
        {
            var session = new GameSession(BuildContent(), state, new ManualClock(Start), new Pcg32Random(seed));
            var spawn = new SpawnTestHandler();
            session.Bind(spawn, spawn);
            return session;
        }

        private static ContentDatabase BuildContent()
        {
            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None),
                new ItemDefinition("item_a_02", "chain_a", 2, "n", "s", 0, ItemFlags.None),
                new ItemDefinition("item_a_03", "chain_a", 3, "n", "s", 0, ItemFlags.None)
            };
            var chains = new[] { new MergeChain("chain_a", "n", new[] { "item_a_01", "item_a_02", "item_a_03" }) };
            return new ContentDatabase(items, chains);
        }

        // Stand-in for a PRNG-consuming command such as a generator tap.
        private readonly struct SpawnTestCommand : ICommand
        {
            public readonly int Count;

            public SpawnTestCommand(int count) => Count = count;

            public string Name => "test_spawn";
        }

        private sealed class SpawnTestHandler : ICommandExecutor<SpawnTestCommand>, ICommandCodec<SpawnTestCommand>
        {
            public CommandResult Execute(GameSession session, in SpawnTestCommand command)
            {
                for (int i = 0; i < command.Count; i++)
                {
                    var cell = new CellCoord(session.Random.NextInt(0, 4), 1);
                    if (!session.State.Board.GetCell(cell).IsEmpty)
                    {
                        session.State.Board.RemoveItem(cell);
                    }

                    string itemId = "item_a_0" + session.Random.NextInt(1, 4);
                    int id = session.State.Board.PlaceNewItem(itemId, cell, ItemInstanceFlags.None);
                    session.Events.Publish(new ItemMergedEvent(cell, cell, id, itemId));
                }

                return CommandResult.Ok();
            }

            public void WriteArgs(in SpawnTestCommand command, IReplayArgWriter writer) => writer.WriteInt("count", command.Count);

            public SpawnTestCommand ReadArgs(IReplayArgReader reader) => new SpawnTestCommand(reader.ReadInt("count"));
        }
    }
}
