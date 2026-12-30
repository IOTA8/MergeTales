using System.Collections.Generic;
using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Random;
using NUnit.Framework;

namespace MergeTales.Tests
{
    /// <summary>
    /// Captures board cells, instance identities, and PRNG state so rejected commands can assert no mutation.
    /// </summary>
    public sealed class SessionSnapshot
    {
        private readonly int _width;
        private readonly int _height;
        private readonly CellLock[] _locks;
        private readonly int[] _instanceIds;
        private readonly Dictionary<int, ItemRecord> _items;
        private readonly int _nextInstanceId;
        private readonly RandomState _random;
        private readonly bool _isDirty;

        private SessionSnapshot(
            int width,
            int height,
            CellLock[] locks,
            int[] instanceIds,
            Dictionary<int, ItemRecord> items,
            int nextInstanceId,
            RandomState random,
            bool isDirty)
        {
            _width = width;
            _height = height;
            _locks = locks;
            _instanceIds = instanceIds;
            _items = items;
            _nextInstanceId = nextInstanceId;
            _random = random;
            _isDirty = isDirty;
        }

        /// <summary>Captures the current session board and PRNG.</summary>
        /// <param name="session">Session to snapshot.</param>
        /// <returns>Immutable snapshot.</returns>
        public static SessionSnapshot Capture(GameSession session)
        {
            BoardState board = session.State.Board;
            int count = board.CellCount;
            var locks = new CellLock[count];
            var instanceIds = new int[count];
            for (int i = 0; i < count; i++)
            {
                CellCoord coord = CellCoord.FromIndex(i, board.Width);
                Cell cell = board.GetCell(coord);
                locks[i] = cell.Lock;
                instanceIds[i] = cell.ItemInstanceId;
            }

            var items = new Dictionary<int, ItemRecord>();
            foreach (ItemInstance item in board.AllInstances)
            {
                items.Add(
                    item.InstanceId,
                    new ItemRecord(item.ItemId, item.Flags, item.Location, item.BoxLayers, item.ExpiresAtUnixSeconds));
            }

            return new SessionSnapshot(
                board.Width,
                board.Height,
                locks,
                instanceIds,
                items,
                board.NextInstanceId,
                session.Random.State,
                session.IsDirty);
        }

        /// <summary>Asserts the session board, instance ids, dirty flag, and PRNG match this snapshot.</summary>
        /// <param name="session">Session after a command.</param>
        /// <param name="because">Optional assertion reason.</param>
        public void AssertUnchanged(GameSession session, string because = null)
        {
            BoardState board = session.State.Board;
            Assert.That(board.Width, Is.EqualTo(_width), because);
            Assert.That(board.Height, Is.EqualTo(_height), because);
            Assert.That(board.NextInstanceId, Is.EqualTo(_nextInstanceId), because);
            Assert.That(session.IsDirty, Is.EqualTo(_isDirty), because);

            RandomState random = session.Random.State;
            Assert.That(random.State, Is.EqualTo(_random.State), because);
            Assert.That(random.Increment, Is.EqualTo(_random.Increment), because);

            for (int i = 0; i < _locks.Length; i++)
            {
                CellCoord coord = CellCoord.FromIndex(i, _width);
                Cell cell = board.GetCell(coord);
                Assert.That(cell.Lock, Is.EqualTo(_locks[i]), because + " lock at " + coord);
                Assert.That(cell.ItemInstanceId, Is.EqualTo(_instanceIds[i]), because + " instance at " + coord);
            }

            var live = new Dictionary<int, ItemInstance>();
            foreach (ItemInstance item in board.AllInstances)
            {
                live.Add(item.InstanceId, item);
            }

            Assert.That(live.Count, Is.EqualTo(_items.Count), because);
            foreach (KeyValuePair<int, ItemRecord> pair in _items)
            {
                Assert.That(live.ContainsKey(pair.Key), Is.True, because + " missing instance " + pair.Key);
                ItemInstance item = live[pair.Key];
                Assert.That(item.ItemId, Is.EqualTo(pair.Value.ItemId), because);
                Assert.That(item.Flags, Is.EqualTo(pair.Value.Flags), because);
                Assert.That(item.Location, Is.EqualTo(pair.Value.Location), because);
                Assert.That(item.BoxLayers, Is.EqualTo(pair.Value.BoxLayers), because);
                Assert.That(item.ExpiresAtUnixSeconds, Is.EqualTo(pair.Value.ExpiresAtUnixSeconds), because);
            }
        }

        private readonly struct ItemRecord
        {
            public readonly string ItemId;
            public readonly ItemInstanceFlags Flags;
            public readonly ItemLocation Location;
            public readonly byte BoxLayers;
            public readonly long ExpiresAtUnixSeconds;

            public ItemRecord(
                string itemId,
                ItemInstanceFlags flags,
                ItemLocation location,
                byte boxLayers,
                long expiresAtUnixSeconds)
            {
                ItemId = itemId;
                Flags = flags;
                Location = location;
                BoxLayers = boxLayers;
                ExpiresAtUnixSeconds = expiresAtUnixSeconds;
            }
        }
    }
}
