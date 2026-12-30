using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MergeTales.Core.Board;
using MergeTales.Core.Random;

namespace MergeTales.Core.Replay
{
    /// <summary>FNV-1a 32-bit hash over a canonical serialization of <see cref="GameState"/>.</summary>
    public static class StateHasher
    {
        private const uint OffsetBasis = 2166136261u;
        private const uint Prime = 16777619u;

        /// <summary>Hashes the given state with a deterministic, order-independent serialization.</summary>
        /// <param name="state">State to hash.</param>
        /// <returns>FNV-1a 32-bit hash.</returns>
        public static uint Hash(GameState state)
        {
            if (state == null)
            {
                throw new System.ArgumentNullException(nameof(state));
            }

            var sb = new StringBuilder(512);
            Append(sb, "cmd=");
            Append(sb, state.CommandCounter.ToString(CultureInfo.InvariantCulture));
            Append(sb, ";next=");
            Append(sb, state.NextInstanceId.ToString(CultureInfo.InvariantCulture));
            Append(sb, ";seen=");
            Append(sb, state.LastSeenUnixSeconds.ToString(CultureInfo.InvariantCulture));
            Append(sb, ";rng=");
            RandomState rng = state.Random;
            Append(sb, rng.State.ToString(CultureInfo.InvariantCulture));
            Append(sb, ",");
            Append(sb, rng.Increment.ToString(CultureInfo.InvariantCulture));

            BoardState board = state.Board;
            Append(sb, ";board=");
            Append(sb, board.Width.ToString(CultureInfo.InvariantCulture));
            Append(sb, "x");
            Append(sb, board.Height.ToString(CultureInfo.InvariantCulture));
            Append(sb, ";cells=");

            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    Cell cell = board.GetCell(new CellCoord(x, y));
                    Append(sb, ((int)cell.Lock).ToString(CultureInfo.InvariantCulture));
                    Append(sb, ":");
                    Append(sb, cell.ItemInstanceId.ToString(CultureInfo.InvariantCulture));
                    Append(sb, ";");
                }
            }

            Append(sb, "items=");
            var ids = new List<int>();
            foreach (ItemInstance item in board.AllInstances)
            {
                ids.Add(item.InstanceId);
            }

            ids.Sort();
            for (int i = 0; i < ids.Count; i++)
            {
                ItemInstance item = board.GetItem(ids[i]);
                Append(sb, item.InstanceId.ToString(CultureInfo.InvariantCulture));
                Append(sb, ":");
                Append(sb, item.ItemId);
                Append(sb, ":");
                Append(sb, ((byte)item.Flags).ToString(CultureInfo.InvariantCulture));
                Append(sb, ":");
                Append(sb, ((byte)item.Location).ToString(CultureInfo.InvariantCulture));
                Append(sb, ":");
                Append(sb, item.ExpiresAtUnixSeconds.ToString(CultureInfo.InvariantCulture));
                Append(sb, ":");
                Append(sb, item.BoxLayers.ToString(CultureInfo.InvariantCulture));
                Append(sb, ";");
            }

            return Fnv1a(sb.ToString());
        }

        private static void Append(StringBuilder sb, string value)
        {
            sb.Append(value);
        }

        private static uint Fnv1a(string text)
        {
            uint hash = OffsetBasis;
            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= Prime;
            }

            return hash;
        }
    }
}
