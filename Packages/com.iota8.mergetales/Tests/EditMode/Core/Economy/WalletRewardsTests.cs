using System.Collections.Generic;
using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Economy;
using MergeTales.Core.Events;
using MergeTales.Core.Random;
using MergeTales.Core.Replay;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core.Economy
{
    public sealed class WalletRewardsTests
    {
        [Test]
        public void Grant_Bundle_AppliesAllBeforePublishingOneEventPerCurrency()
        {
            GameSession session = CreateSession();
            var seen = new List<string>();
            session.Events.Subscribe<CurrencyChangedEvent>(e =>
                seen.Add($"{e.CurrencyId}:{e.Previous}->{e.Current}/gems={session.State.Wallet.Get("gems")}"));

            CommandResult result = Grant(session, Coins(10), Gems(2), Coins(5));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Wallet.Get("coins"), Is.EqualTo(15));
            Assert.That(seen, Is.EqualTo(new[] { "coins:0->15/gems=2", "gems:0->2/gems=2" }));
            Assert.That(session.IsDirty, Is.True);
        }

        [Test]
        public void Grant_ClampsToMaxAmount()
        {
            GameSession session = CreateSession();
            Grant(session, Gems(8), Gems(8));
            Assert.That(session.State.Wallet.Get("gems"), Is.EqualTo(10));

            int events = 0;
            session.Events.Subscribe<CurrencyChangedEvent>(_ => events++);
            Assert.That(Grant(session, Gems(1)).Succeeded, Is.True);
            Assert.That(events, Is.EqualTo(0));
        }

        [Test]
        public void Grant_InvalidEntry_RejectsWholeBundle()
        {
            GameSession session = CreateSession();

            Assert.That(Grant(session, Coins(10), new Reward(RewardKind.Currency, "missing", 1)).Failure,
                Is.EqualTo(CommandFailure.UnknownContent));
            Assert.That(Grant(session, Coins(10), new Reward(RewardKind.Energy, null, 1)).Failure,
                Is.EqualTo(CommandFailure.UnknownContent));
            Assert.That(Grant(session, Coins(10), null).Failure, Is.EqualTo(CommandFailure.UnknownContent));
            Assert.That(Grant(session, Coins(10), Coins(0)).Failure, Is.EqualTo(CommandFailure.InvalidAmount));
            Assert.That(Grant(session).Failure, Is.EqualTo(CommandFailure.InvalidAmount));
            Assert.That(session.State.Wallet.Snapshot().Count, Is.EqualTo(0));
            Assert.That(session.IsDirty, Is.False);
        }

        [Test]
        public void Spend_DeductsOrRejectsWithTypedFailure()
        {
            GameSession session = CreateSession();
            Grant(session, Coins(5));
            Wallet wallet = session.State.Wallet;
            CommandFailure rejected = CommandFailure.None;
            session.Events.Subscribe<CommandRejectedEvent>(e => rejected = e.Reason);

            Assert.That(wallet.CanAfford("coins", 5), Is.True);
            Assert.That(wallet.CanAfford("coins", 6), Is.False);
            Assert.That(Spend(session, "coins", 6), Is.EqualTo(CommandFailure.NotEnoughCurrency));
            Assert.That(rejected, Is.EqualTo(CommandFailure.NotEnoughCurrency));
            Assert.That(Spend(session, "coins", -1), Is.EqualTo(CommandFailure.InvalidAmount));
            Assert.That(Spend(session, "missing", 1), Is.EqualTo(CommandFailure.UnknownContent));
            Assert.That(wallet.Get("coins"), Is.EqualTo(5));

            Assert.That(Spend(session, "coins", 5), Is.EqualTo(CommandFailure.None));
            Assert.That(wallet.Get("coins"), Is.EqualTo(0));
            Assert.That(wallet.Snapshot().Count, Is.EqualTo(0));
        }

        [Test]
        public void Wallet_GuardsBoundsAndRestores()
        {
            var wallet = new Wallet(new Dictionary<string, long> { { "coins", 20 }, { "gems", 0 } });
            Assert.That(wallet.Snapshot().Count, Is.EqualTo(1));
            Assert.That(wallet.Add("coins", 1, maxAmount: 10), Is.EqualTo(20));
            Assert.That(wallet.Add("coins", long.MaxValue), Is.EqualTo(long.MaxValue));
            Assert.That(wallet.CanAfford("coins", -1), Is.False);
            Assert.That(wallet.TrySpend("coins", -1), Is.False);
            Assert.That(() => wallet.Add("coins", -1), Throws.TypeOf<System.ArgumentOutOfRangeException>());
            Assert.That(() => new Wallet(new Dictionary<string, long> { { "coins", -1 } }), Throws.ArgumentException);
        }

        [Test]
        public void Snapshot_AndHash_AreIndependentOfInsertionOrder()
        {
            var a = new GameState(new BoardState(1, 1));
            var b = new GameState(new BoardState(1, 1));
            a.Wallet.Add("stars", 3);
            a.Wallet.Add("coins", 5);
            b.Wallet.Add("coins", 5);
            b.Wallet.Add("stars", 3);

            IReadOnlyDictionary<string, long> snapshot = a.Wallet.Snapshot();
            Assert.That(snapshot.Keys, Is.EqualTo(new[] { "coins", "stars" }));
            Assert.That(StateHasher.Hash(a), Is.EqualTo(StateHasher.Hash(b)));

            GameState clone = a.Clone();
            clone.Wallet.Add("coins", 1);
            Assert.That(a.Wallet.Get("coins"), Is.EqualTo(5));
            Assert.That(StateHasher.Hash(clone), Is.Not.EqualTo(StateHasher.Hash(a)));
        }

        [Test]
        public void CurrencyDefinition_ValidatesIdCapAndDuplicates()
        {
            Assert.That(() => new CurrencyDefinition("Bad Id", "n", "i"), Throws.ArgumentException);
            Assert.That(() => new CurrencyDefinition("coins", "n", "i", -1), Throws.TypeOf<System.ArgumentOutOfRangeException>());
            var coins = new CurrencyDefinition("coins", "n", "i");
            Assert.That(() => BuildContent(coins, coins), Throws.ArgumentException);
            Assert.That(BuildContent().Currencies.Count, Is.EqualTo(0));
        }

        [Test]
        public void EconomyCommands_ReplayExactly()
        {
            GameSession session = CreateSession();
            ReplayLog log = ReplayRecorder.Start(session, 1UL).Log;
            Grant(session, Coins(10), Gems(3));
            Spend(session, "coins", 4);
            Spend(session, "gems", 50);
            Grant(session, new Reward[] { null });

            ReplayResult result = ReplayPlayer.Replay(log, session.Content, new GameState(new BoardState(2, 2)));

            Assert.That(result.Matched, Is.True, result.Detail);
            Assert.That(log.Commands.Count, Is.EqualTo(4));
            Assert.That(result.Session.State.Wallet.Get("coins"), Is.EqualTo(6));
        }

        private static Reward Coins(int amount) => new Reward(RewardKind.Currency, "coins", amount);

        private static Reward Gems(int amount) => new Reward(RewardKind.Currency, "gems", amount);

        private static CommandResult Grant(GameSession session, params Reward[] rewards) =>
            session.Execute(new GrantRewardsCommand("test_gift", rewards));

        private static CommandFailure Spend(GameSession session, string id, long amount) =>
            session.Execute(new SpendCurrencyCommand(id, amount)).Failure;

        private static GameSession CreateSession()
        {
            ContentDatabase content = BuildContent(
                new CurrencyDefinition("coins", "currency.coins", "icon.coins"),
                new CurrencyDefinition("gems", "currency.gems", "icon.gems", 10));
            return new GameSession(content, new GameState(new BoardState(2, 2)), new ManualClock(0), new Pcg32Random(1UL));
        }

        private static ContentDatabase BuildContent(params CurrencyDefinition[] currencies)
        {
            var items = new[] { new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None) };
            var chains = new[] { new MergeChain("chain_a", "n", new[] { "item_a_01" }) };
            return new ContentDatabase(items, chains, currencies: currencies);
        }
    }
}
