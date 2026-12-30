using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Energy;
using MergeTales.Core.Random;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Headless
{
    /// <summary>Headless coverage for energy regen and spend (spec 5.6 / 10.3).</summary>
    public sealed class EnergyRegenHeadlessTests
    {
        [Test]
        public void OfflineRegen_KeepsRemainderAndCapsAtMax()
        {
            var clock = new ManualClock(1_000_000);
            GameSession session = NewGame(clock, energy: 50, maxEnergy: 100, regenInterval: 120);

            clock.Advance(120 * 10 + 30);
            session.Tick();
            Assert.That(session.State.Energy.Current, Is.EqualTo(60));
            Assert.That(session.State.Energy.LastRegenUnixSeconds, Is.EqualTo(1_000_000L + 1200));

            clock.Advance(120 * 1000);
            session.Tick();
            Assert.That(session.State.Energy.Current, Is.EqualTo(100));
        }

        [Test]
        public void ClockMovedBackwards_GrantsNothing()
        {
            var clock = new ManualClock(1_000_000);
            GameSession session = NewGame(clock, energy: 10, maxEnergy: 100, regenInterval: 120);
            clock.Set(900_000);
            session.Tick();
            Assert.That(session.State.Energy.Current, Is.EqualTo(10));
        }

        [Test]
        public void SpendEnergyCommand_RejectsWhenEmpty()
        {
            var clock = new ManualClock(0);
            GameSession session = NewGame(clock, energy: 0, maxEnergy: 100, regenInterval: 120);
            CommandResult result = session.Execute(new SpendEnergyCommand(1));
            Assert.That(result.Failure, Is.EqualTo(CommandFailure.NotEnoughEnergy));
            Assert.That(session.State.Energy.Current, Is.EqualTo(0));
        }

        private static GameSession NewGame(ManualClock clock, int energy, int maxEnergy, int regenInterval)
        {
            var energyConfig = new EnergyConfig(maxEnergy, regenInterval, 1, false);
            var items = new[]
            {
                new ItemDefinition("item_a_01", "chain_a", 1, "n", "s", 0, ItemFlags.None)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "n", new[] { "item_a_01" })
            };
            var content = new ContentDatabase(items, chains, energyConfig);
            var state = new GameState(new BoardState(2, 2), new EnergyState(energy, clock.UtcNowUnixSeconds));
            return new GameSession(content, state, clock, new Pcg32Random(1UL));
        }
    }
}
