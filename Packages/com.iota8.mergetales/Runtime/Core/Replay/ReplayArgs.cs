using System;
using System.Collections.Generic;
using MergeTales.Core.Board;
using MergeTales.Core.Commands;

namespace MergeTales.Core.Replay
{
    /// <summary>Mutable named-argument bag used while recording or playing a command.</summary>
    public sealed class ReplayArgs : IReplayArgWriter, IReplayArgReader
    {
        private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();

        /// <inheritdoc />
        public void WriteInt(string key, int value)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            _ints[key] = value;
        }

        /// <inheritdoc />
        public void WriteCell(string key, CellCoord cell)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            _ints[key + ".x"] = cell.X;
            _ints[key + ".y"] = cell.Y;
        }

        /// <inheritdoc />
        public int ReadInt(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (!_ints.TryGetValue(key, out int value))
            {
                throw new KeyNotFoundException($"Replay arg '{key}' is missing.");
            }

            return value;
        }

        /// <inheritdoc />
        public CellCoord ReadCell(string key)
        {
            return new CellCoord(ReadInt(key + ".x"), ReadInt(key + ".y"));
        }

        /// <summary>Copies stored ints into a new dictionary sorted by key for hashing/diagnostics.</summary>
        /// <returns>Sorted snapshot.</returns>
        public IReadOnlyList<KeyValuePair<string, int>> SnapshotSorted()
        {
            var list = new List<KeyValuePair<string, int>>(_ints.Count);
            foreach (KeyValuePair<string, int> pair in _ints)
            {
                list.Add(pair);
            }

            list.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return list;
        }
    }
}
