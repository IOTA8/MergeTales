using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MergeTales.Core.Board;

namespace MergeTales.Core.Replay
{
    /// <summary>FNV-1a 32-bit hash over a canonical serialization of <see cref="GameState"/>.</summary>
    public static class StateHasher
    {
        private const uint OffsetBasis = 2166136261u;
        private const uint Prime = 16777619u;

        /// <summary>Hashes the given state. Unordered collections are sorted first.</summary>
        /// <param name="state">State to hash.</param>
        /// <returns>FNV-1a 32-bit hash.</returns>
        public static uint Hash(GameState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var sb = new StringBuilder(512);
            sb.Append("cmd=");
            Num(sb, state.CommandCounter);
            sb.Append("next=");
            Num(sb, state.NextInstanceId);
            sb.Append("seen=");
            Num(sb, state.LastSeenUnixSeconds);
            sb.Append("rng=");
            sb.Append(state.Random.State.ToString(CultureInfo.InvariantCulture)).Append(';');
            sb.Append(state.Random.Increment.ToString(CultureInfo.InvariantCulture)).Append(';');
            WriteBoard(sb, state.Board);
            sb.Append("wallet=");
            foreach (KeyValuePair<string, long> balance in state.Wallet.Snapshot())
            {
                Str(sb, balance.Key);
                Num(sb, balance.Value);
            }

            return Fnv1a(sb.ToString());
        }

        /// <summary>Formats a hash as eight lowercase hex digits.</summary>
        /// <param name="hash">Hash value.</param>
        /// <returns>Hex string.</returns>
        public static string ToHex(uint hash) => hash.ToString("x8", CultureInfo.InvariantCulture);

        private static void WriteBoard(StringBuilder sb, BoardState board)
        {
            sb.Append("board=");
            Num(sb, board.Width);
            Num(sb, board.Height);
            for (int i = 0; i < board.CellCount; i++)
            {
                Cell cell = board.GetCell(CellCoord.FromIndex(i, board.Width));
                Num(sb, (int)cell.Lock);
                Num(sb, cell.ItemInstanceId);
            }

            var items = new List<ItemInstance>(board.AllInstances);
            items.Sort((a, b) => a.InstanceId.CompareTo(b.InstanceId));
            sb.Append("items=");
            for (int i = 0; i < items.Count; i++)
            {
                ItemInstance item = items[i];
                Num(sb, item.InstanceId);
                Str(sb, item.ItemId);
                Num(sb, (int)item.Flags);
                Num(sb, (int)item.Location);
                Num(sb, item.ExpiresAtUnixSeconds);
                Num(sb, item.BoxLayers);
            }
        }

        private static void Num(StringBuilder sb, long value)
        {
            sb.Append(value.ToString(CultureInfo.InvariantCulture)).Append(';');
        }

        // Length prefix keeps arbitrary strings unambiguous.
        private static void Str(StringBuilder sb, string value)
        {
            value = value ?? string.Empty;
            Num(sb, value.Length);
            sb.Append(value).Append(';');
        }

        private static uint Fnv1a(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            uint hash = OffsetBasis;
            for (int i = 0; i < bytes.Length; i++)
            {
                hash = unchecked((hash ^ bytes[i]) * Prime);
            }

            return hash;
        }
    }
}
