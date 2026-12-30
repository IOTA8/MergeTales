using MergeTales.Core;
using MergeTales.Core.Events;
using NUnit.Framework;

namespace MergeTales.Tests
{
    /// <summary>Counts board-related events published during a command under test.</summary>
    public sealed class EventProbe
    {
        private readonly Subscription _moved;
        private readonly Subscription _merged;
        private readonly Subscription _swapped;
        private readonly Subscription _rejected;
        private readonly Subscription _unlocked;

        /// <summary>ItemMovedEvent count.</summary>
        public int Moved { get; private set; }

        /// <summary>ItemMergedEvent count.</summary>
        public int Merged { get; private set; }

        /// <summary>ItemsSwappedEvent count.</summary>
        public int Swapped { get; private set; }

        /// <summary>CommandRejectedEvent count.</summary>
        public int Rejected { get; private set; }

        /// <summary>CellUnlockedEvent count.</summary>
        public int Unlocked { get; private set; }

        private EventProbe(GameSession session)
        {
            _moved = session.Events.Subscribe<ItemMovedEvent>(_ => Moved++);
            _merged = session.Events.Subscribe<ItemMergedEvent>(_ => Merged++);
            _swapped = session.Events.Subscribe<ItemsSwappedEvent>(_ => Swapped++);
            _rejected = session.Events.Subscribe<CommandRejectedEvent>(_ => Rejected++);
            _unlocked = session.Events.Subscribe<CellUnlockedEvent>(_ => Unlocked++);
        }

        /// <summary>Attaches counters to the session bus.</summary>
        /// <param name="session">Session under test.</param>
        /// <returns>Probe instance.</returns>
        public static EventProbe Attach(GameSession session)
        {
            return new EventProbe(session);
        }

        /// <summary>Disposes subscriptions.</summary>
        public void Dispose()
        {
            _moved.Dispose();
            _merged.Dispose();
            _swapped.Dispose();
            _rejected.Dispose();
            _unlocked.Dispose();
        }

        /// <summary>Asserts no move, merge, swap, or unlock events (rejection may still fire).</summary>
        /// <param name="because">Optional reason.</param>
        public void AssertNoMutationEvents(string because = null)
        {
            Assert.That(Moved, Is.EqualTo(0), because);
            Assert.That(Merged, Is.EqualTo(0), because);
            Assert.That(Swapped, Is.EqualTo(0), because);
            Assert.That(Unlocked, Is.EqualTo(0), because);
        }
    }
}
