using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Energy;
using MergeTales.Core.Events;
using MergeTales.Core.Random;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core.Energy
{
    public sealed class EnergyRegenTests
    {
        [Test]
        public void OfflineRegen_KeepsRemainderAndCapsAtMax()
        {
            var clock = new ManualClock(1_000_000);
            GameSession session = NewGame(clock, energy: 50, maxEnergy: 100, regenInterval: 120);

            clock.Advance(120 * 10 + 30); // 10 ticks + 30 s remainder
            session.Tick();
            Assert.That(session.State.Energy.Current, Is.EqualTo(60));
            Assert.That(
                session.State.Energy.LastRegenUnixSeconds,
                Is.EqualTo(1_000_000L + (120 * 10)),
                "Remainder (30s) must be kept on the regen anchor.");

            clock.Advance(120 * 1000); // far more than needed to fill
            session.Tick();
            Assert.That(session.State.Energy.Current, Is.EqualTo(100));
            Assert.That(
                session.State.Energy.LastRegenUnixSeconds,
                Is.EqualTo(clock.UtcNowUnixSeconds),
                "Hitting max re-anchors to now.");
        }

        [Test]
        public void ClockMovedBackwards_GrantsNothing()
        {
            var clock = new ManualClock(1_000_000);
            GameSession session = NewGame(clock, energy: 10, maxEnergy: 100, regenInterval: 120);

            clock.Set(900_000);
            session.Tick();

            Assert.That(session.State.Energy.Current, Is.EqualTo(10));
            Assert.That(session.State.Energy.LastRegenUnixSeconds, Is.EqualTo(900_000L));
        }

        [Test]
        public void Regen_AlwaysCapsAtMax_AddMayExceedWhenConfigured()
        {
            var clock = new ManualClock(0);
            GameSession session = NewGame(clock, energy: 99, maxEnergy: 100, regenInterval: 10, regenAmount: 5);

            clock.Advance(10);
            session.Tick();
            Assert.That(session.State.Energy.Current, Is.EqualTo(100), "Regen always caps at MaxEnergy.");

            // Even with RegenAboveMaxAllowed, Tick/ApplyRegen must not exceed max.
            var aboveClock = new ManualClock(0);
            GameSession above = NewGame(
                aboveClock,
                energy: 99,
                maxEnergy: 100,
                regenInterval: 10,
                regenAmount: 5,
                regenAboveMax: true);
            aboveClock.Advance(10);
            above.Tick();
            Assert.That(above.State.Energy.Current, Is.EqualTo(100));

            var service = new EnergyService();
            var state = new EnergyState(90, 0);
            service.Add(state, new EnergyConfig(100, 120, 1, true), 50, 0);
            Assert.That(state.Current, Is.EqualTo(140), "Add may exceed max when RegenAboveMaxAllowed.");
        }

        [Test]
        public void Spend_WhileFull_ReanchorsRegenTimer()
        {
            var clock = new ManualClock(5_000);
            GameSession session = NewGame(clock, energy: 100, maxEnergy: 100, regenInterval: 120);
            session.Tick(); // re-anchor while full

            CommandResult result = session.Execute(new SpendEnergyCommand(1));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(session.State.Energy.Current, Is.EqualTo(99));
            Assert.That(session.State.Energy.LastRegenUnixSeconds, Is.EqualTo(5_000L));
        }

        [Test]
        public void Spend_NotEnoughEnergy_RejectsWithoutChangingState()
        {
            var clock = new ManualClock(1_000);
            GameSession session = NewGame(clock, energy: 2, maxEnergy: 100, regenInterval: 120);
            long anchor = session.State.Energy.LastRegenUnixSeconds;
            CommandFailure? seen = null;
            session.Events.Subscribe<CommandRejectedEvent>(e => seen = e.Reason);

            CommandResult result = session.Execute(new SpendEnergyCommand(3));

            Assert.That(result.Failure, Is.EqualTo(CommandFailure.NotEnoughEnergy));
            Assert.That(session.State.Energy.Current, Is.EqualTo(2));
            Assert.That(session.State.Energy.LastRegenUnixSeconds, Is.EqualTo(anchor));
            Assert.That(seen, Is.EqualTo(CommandFailure.NotEnoughEnergy));
        }

        [Test]
        public void Tick_PublishesEnergyChanged_WhenRegenOccurs()
        {
            var clock = new ManualClock(0);
            GameSession session = NewGame(clock, energy: 10, maxEnergy: 100, regenInterval: 60);
            EnergyChangedEvent? evt = null;
            session.Events.Subscribe<EnergyChangedEvent>(e => evt = e);

            clock.Advance(120);
            session.Tick();

            Assert.That(evt.HasValue, Is.True);
            Assert.That(evt.Value.Previous, Is.EqualTo(10));
            Assert.That(evt.Value.Current, Is.EqualTo(12));
            Assert.That(evt.Value.Max, Is.EqualTo(100));
        }

        [Test]
        public void EnergyService_SecondsUntilNextRegen_UsesRemainder()
        {
            var service = new EnergyService();
            var state = new EnergyState(50, 1_000);
            var config = new EnergyConfig(100, 120, 1, false);

            Assert.That(service.SecondsUntilNextRegen(state, config, 1_000 + 30), Is.EqualTo(90));
            Assert.That(service.SecondsUntilNextRegen(state, config, 1_000), Is.EqualTo(120));

            state.Current = 100;
            Assert.That(service.SecondsUntilNextRegen(state, config, 1_000), Is.EqualTo(0));
        }

        [Test]
        public void EnergyService_Add_CapsUnlessAboveMaxAllowed()
        {
            var service = new EnergyService();
            var state = new EnergyState(90, 0);
            var capped = new EnergyConfig(100, 120, 1, false);
            service.Add(state, capped, 50, 0);
            Assert.That(state.Current, Is.EqualTo(100));

            state = new EnergyState(90, 0);
            var uncapped = new EnergyConfig(100, 120, 1, true);
            service.Add(state, uncapped, 50, 0);
            Assert.That(state.Current, Is.EqualTo(140));
        }

        private static GameSession NewGame(
            ManualClock clock,
            int energy,
            int maxEnergy,
            int regenInterval,
            int regenAmount = 1,
            bool regenAboveMax = false)
        {
            var energyConfig = new EnergyConfig(maxEnergy, regenInterval, regenAmount, regenAboveMax);
            ContentDatabase content = BuildContent(energyConfig);
            var state = new GameState(
                new BoardState(2, 2),
                new EnergyState(energy, clock.UtcNowUnixSeconds));
            return new GameSession(content, state, clock, new Pcg32Random(1UL));
        }

        private static ContentDatabase BuildContent(EnergyConfig energy)
        {
            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "n", new[] { "item_a_01" })
            };
            return new ContentDatabase(items, chains, energy);
        }
    }
}
