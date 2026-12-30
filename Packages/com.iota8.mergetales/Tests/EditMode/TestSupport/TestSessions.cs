using System;
using System.Collections.Generic;
using MergeTales.Core;
using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Random;
using MergeTales.Core.Time;

namespace MergeTales.Tests
{
    /// <summary>
    /// Builds generic in-code content and seeded sessions for EditMode and headless Core tests (spec 10.3).
    /// Layout tokens are space-separated: <c>.</c> empty, <c>#</c> blocked, <c>L</c>/<c>F</c> locked/fogged empty,
    /// <c>item_id</c> open item, <c>W:item_id</c> webbed, <c>L:item_id</c> locked+item, <c>F:item_id</c> fogged+item.
    /// </summary>
    public static class TestSessions
    {
        /// <summary>Default sample board width (7×9).</summary>
        public const int DefaultWidth = 7;

        /// <summary>Default sample board height (7×9).</summary>
        public const int DefaultHeight = 9;

        /// <summary>
        /// Builds a single merge chain with <paramref name="tierCount"/> tiers.
        /// Item ids are <c>{itemPrefix}_01</c> … zero-padded to two digits.
        /// </summary>
        /// <param name="tierCount">Number of tiers (≥ 1).</param>
        /// <param name="chainId">Stable chain id.</param>
        /// <param name="itemPrefix">Item id prefix before the tier suffix.</param>
        /// <returns>Immutable content database.</returns>
        public static ContentDatabase BuildChainContent(
            int tierCount = 3,
            string chainId = "chain_a",
            string itemPrefix = "item_a")
        {
            if (tierCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(tierCount), "tierCount must be ≥ 1.");
            }

            var items = new ItemDefinition[tierCount];
            var itemIds = new string[tierCount];
            for (int tier = 1; tier <= tierCount; tier++)
            {
                string id = itemPrefix + "_" + tier.ToString("00");
                itemIds[tier - 1] = id;
                items[tier - 1] = new ItemDefinition(
                    id,
                    chainId,
                    tier,
                    "n." + id,
                    "s." + id,
                    0,
                    ItemFlags.None);
            }

            var chains = new[]
            {
                new MergeChain(chainId, "n." + chainId, itemIds)
            };
            return new ContentDatabase(items, chains);
        }

        /// <summary>
        /// Creates a seeded session with an empty board.
        /// </summary>
        /// <param name="width">Board width.</param>
        /// <param name="height">Board height.</param>
        /// <param name="seed">PCG32 seed (stream defaults to 54).</param>
        /// <param name="clock">Optional clock; defaults to <see cref="ManualClock"/> at 0.</param>
        /// <param name="content">Optional content; defaults to a 3-tier sample chain.</param>
        /// <param name="config">Optional session config.</param>
        /// <returns>Ready session.</returns>
        public static GameSession NewSession(
            int width = DefaultWidth,
            int height = DefaultHeight,
            ulong seed = 1UL,
            ManualClock clock = null,
            ContentDatabase content = null,
            SessionConfig config = null)
        {
            ContentDatabase db = content ?? BuildChainContent();
            var state = new GameState(new BoardState(width, height));
            IClock sessionClock = clock ?? new ManualClock(0L);
            return new GameSession(db, state, sessionClock, new Pcg32Random(seed), config);
        }

        /// <summary>
        /// Creates a seeded session and fills the board from ASCII rows (non-square boards allowed).
        /// </summary>
        /// <param name="rows">One string per row; tokens separated by whitespace.</param>
        /// <param name="seed">PCG32 seed.</param>
        /// <param name="clock">Optional clock.</param>
        /// <param name="content">Optional content; when null, a chain covering every placed item id is built.</param>
        /// <param name="config">Optional session config.</param>
        /// <returns>Ready session with the layout applied.</returns>
        public static GameSession WithBoard(
            string[] rows,
            ulong seed = 1UL,
            ManualClock clock = null,
            ContentDatabase content = null,
            SessionConfig config = null)
        {
            if (rows == null || rows.Length == 0)
            {
                throw new ArgumentException("Board layout must include at least one row.", nameof(rows));
            }

            string[][] tokens = ParseRows(rows, out int width, out int height);
            ContentDatabase db = content ?? BuildContentForLayout(tokens);
            GameSession session = NewSession(width, height, seed, clock, db, config);
            ApplyLayout(session, tokens);
            return session;
        }

        /// <summary>Places an item via the internal board API (requires InternalsVisibleTo).</summary>
        /// <param name="session">Session.</param>
        /// <param name="itemId">Content id.</param>
        /// <param name="coord">Empty cell.</param>
        /// <param name="flags">Initial flags.</param>
        /// <returns>Allocated instance id.</returns>
        public static int Place(
            GameSession session,
            string itemId,
            CellCoord coord,
            ItemInstanceFlags flags = ItemInstanceFlags.None)
        {
            return session.State.Board.PlaceNewItem(itemId, coord, flags);
        }

        /// <summary>Sets a cell lock via the internal board API.</summary>
        /// <param name="session">Session.</param>
        /// <param name="coord">Cell.</param>
        /// <param name="lockState">Lock state.</param>
        public static void SetLock(GameSession session, CellCoord coord, CellLock lockState)
        {
            session.State.Board.SetLock(coord, lockState);
        }

        private static string[][] ParseRows(string[] rows, out int width, out int height)
        {
            height = rows.Length;
            width = 0;
            var parsed = new string[height][];
            for (int y = 0; y < height; y++)
            {
                if (rows[y] == null)
                {
                    throw new ArgumentException("Layout row must not be null.", nameof(rows));
                }

                string[] parts = SplitTokens(rows[y]);
                if (parts.Length > width)
                {
                    width = parts.Length;
                }

                parsed[y] = parts;
            }

            if (width == 0)
            {
                throw new ArgumentException("Layout rows must contain at least one token.", nameof(rows));
            }

            return parsed;
        }

        private static string[] SplitTokens(string row)
        {
            var list = new List<string>();
            int i = 0;
            while (i < row.Length)
            {
                while (i < row.Length && char.IsWhiteSpace(row[i]))
                {
                    i++;
                }

                if (i >= row.Length)
                {
                    break;
                }

                int start = i;
                while (i < row.Length && !char.IsWhiteSpace(row[i]))
                {
                    i++;
                }

                list.Add(row.Substring(start, i - start));
            }

            return list.ToArray();
        }

        private static ContentDatabase BuildContentForLayout(string[][] tokens)
        {
            var ids = new HashSet<string>();
            for (int y = 0; y < tokens.Length; y++)
            {
                for (int x = 0; x < tokens[y].Length; x++)
                {
                    if (TryParseItemToken(tokens[y][x], out _, out string itemId) && itemId != null)
                    {
                        ids.Add(itemId);
                    }
                }
            }

            int maxTier = 3;
            foreach (string id in ids)
            {
                int tier = ParseTierSuffix(id);
                if (tier > maxTier)
                {
                    maxTier = tier;
                }
            }

            return BuildChainContent(maxTier);
        }

        private static int ParseTierSuffix(string itemId)
        {
            int underscore = itemId.LastIndexOf('_');
            if (underscore < 0 || underscore == itemId.Length - 1)
            {
                return 1;
            }

            if (int.TryParse(itemId.Substring(underscore + 1), out int tier) && tier > 0)
            {
                return tier;
            }

            return 1;
        }

        private static void ApplyLayout(GameSession session, string[][] tokens)
        {
            for (int y = 0; y < tokens.Length; y++)
            {
                string[] row = tokens[y];
                for (int x = 0; x < session.State.Board.Width; x++)
                {
                    string token = x < row.Length ? row[x] : ".";
                    ApplyToken(session, new CellCoord(x, y), token);
                }
            }
        }

        private static void ApplyToken(GameSession session, CellCoord coord, string token)
        {
            if (token == ".")
            {
                return;
            }

            if (token == "#")
            {
                SetLock(session, coord, CellLock.Blocked);
                return;
            }

            if (token == "L")
            {
                SetLock(session, coord, CellLock.Locked);
                return;
            }

            if (token == "F")
            {
                SetLock(session, coord, CellLock.Fogged);
                return;
            }

            if (!TryParseItemToken(token, out CellLock cellLock, out string itemId) || itemId == null)
            {
                throw new ArgumentException("Unknown board layout token: '" + token + "'.");
            }

            if (cellLock != CellLock.Open)
            {
                SetLock(session, coord, cellLock);
            }

            ItemInstanceFlags flags = ItemInstanceFlags.None;
            if (token.Length >= 2 && token[0] == 'W' && token[1] == ':')
            {
                flags = ItemInstanceFlags.Webbed;
            }

            Place(session, itemId, coord, flags);
        }

        private static bool TryParseItemToken(string token, out CellLock cellLock, out string itemId)
        {
            cellLock = CellLock.Open;
            itemId = null;
            if (string.IsNullOrEmpty(token) || token == "." || token == "#" || token == "L" || token == "F")
            {
                return false;
            }

            if (token.Length >= 2 && token[1] == ':')
            {
                char prefix = token[0];
                itemId = token.Substring(2);
                if (prefix == 'W')
                {
                    cellLock = CellLock.Open;
                    return itemId.Length > 0;
                }

                if (prefix == 'L')
                {
                    cellLock = CellLock.Locked;
                    return itemId.Length > 0;
                }

                if (prefix == 'F')
                {
                    cellLock = CellLock.Fogged;
                    return itemId.Length > 0;
                }

                return false;
            }

            itemId = token;
            return true;
        }
    }
}
