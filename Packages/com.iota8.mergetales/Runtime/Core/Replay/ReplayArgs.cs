using System;
using System.Collections.Generic;
using MergeTales.Core.Board;
using MergeTales.Core.Commands;

namespace MergeTales.Core.Replay
{
    /// <summary>Named command arguments of one replay entry, kept in write order.</summary>
    public sealed class ReplayArgs : IReplayArgWriter, IReplayArgReader
    {
        private readonly List<ReplayArg> _args = new List<ReplayArg>(4);
        private bool _frozen;

        /// <summary>Arguments in the order the codec wrote them.</summary>
        public IReadOnlyList<ReplayArg> All => _args;

        /// <inheritdoc />
        public void WriteInt(string key, long value)
        {
            Add(new ReplayArg(key, ReplayArgKind.Integer, value, null, default));
        }

        /// <inheritdoc />
        public void WriteString(string key, string value)
        {
            Add(new ReplayArg(key, ReplayArgKind.String, 0, value, default));
        }

        /// <inheritdoc />
        public void WriteCell(string key, CellCoord cell)
        {
            Add(new ReplayArg(key, ReplayArgKind.Cell, 0, null, cell));
        }

        /// <inheritdoc />
        public int ReadInt(string key)
        {
            long value = ReadLong(key);
            if (value < int.MinValue || value > int.MaxValue)
            {
                throw new FormatException($"Replay arg '{key}' does not fit in 32 bits.");
            }

            return (int)value;
        }

        /// <inheritdoc />
        public long ReadLong(string key) => Find(key, ReplayArgKind.Integer).Integer;

        /// <inheritdoc />
        public string ReadString(string key) => Find(key, ReplayArgKind.String).Text;

        /// <inheritdoc />
        public CellCoord ReadCell(string key) => Find(key, ReplayArgKind.Cell).Cell;

        /// <summary>Prevents further writes once the arguments belong to an entry.</summary>
        internal void Freeze()
        {
            _frozen = true;
        }

        private void Add(ReplayArg arg)
        {
            if (arg.Key == null)
            {
                throw new ArgumentNullException("key");
            }

            if (_frozen)
            {
                throw new InvalidOperationException("Replay args are read-only once recorded.");
            }

            if (IndexOf(arg.Key) >= 0)
            {
                throw new ArgumentException($"Duplicate replay arg '{arg.Key}'.", "key");
            }

            _args.Add(arg);
        }

        private ReplayArg Find(string key, ReplayArgKind kind)
        {
            int index = IndexOf(key);
            if (index < 0 || _args[index].Kind != kind)
            {
                throw new FormatException($"Replay arg '{key}' is missing or has the wrong type.");
            }

            return _args[index];
        }

        private int IndexOf(string key)
        {
            for (int i = 0; i < _args.Count; i++)
            {
                if (string.Equals(_args[i].Key, key, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
