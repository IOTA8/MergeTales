using System;
using MergeTales.Core.Board;
using MergeTales.Core.Events;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class EventBusTests
    {
        [Test]
        public void Publish_DeliversInSubscriptionOrder()
        {
            var bus = new EventBus();
            var order = new int[3];
            int write = 0;

            bus.Subscribe<ItemMovedEvent>(_ => order[write++] = 1);
            bus.Subscribe<ItemMovedEvent>(_ => order[write++] = 2);
            bus.Subscribe<ItemMovedEvent>(_ => order[write++] = 3);

            bus.Publish(new ItemMovedEvent(new CellCoord(0, 0), new CellCoord(1, 0), 7));

            Assert.That(write, Is.EqualTo(3));
            Assert.That(order, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void Dispose_UnsubscribesHandler()
        {
            var bus = new EventBus();
            int count = 0;
            Subscription sub = bus.Subscribe<ItemMovedEvent>(_ => count++);
            sub.Dispose();

            bus.Publish(new ItemMovedEvent(new CellCoord(0, 0), new CellCoord(1, 0), 1));
            Assert.That(count, Is.EqualTo(0));
        }

        [Test]
        public void Publish_HandlerException_DoesNotStopOtherHandlers()
        {
            var bus = new EventBus();
            int second = 0;
            bus.Subscribe<ItemMovedEvent>(_ => throw new InvalidOperationException("boom"));
            bus.Subscribe<ItemMovedEvent>(_ => second++);

            bus.Publish(new ItemMovedEvent(default, default, 1));
            Assert.That(second, Is.EqualTo(1));
        }

        [Test]
        public void Publish_AfterWarmUp_AllocatesZeroBytes()
        {
            var bus = new EventBus();
            int sink = 0;
            bus.Subscribe<ItemMovedEvent>(e => sink += e.InstanceId);

            var evt = new ItemMovedEvent(new CellCoord(0, 0), new CellCoord(1, 0), 1);

            // Warm-up: JIT, dictionary hit, delegate invoke.
            for (int i = 0; i < 100; i++)
            {
                bus.Publish(in evt);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                bus.Publish(in evt);
            }

            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(after - before, Is.EqualTo(0L), "Publish must allocate 0 B after warm-up.");
            Assert.That(sink, Is.GreaterThan(0));
        }
    }
}
