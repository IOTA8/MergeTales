using System;
using System.Collections.Generic;

namespace MergeTales.Core.Board
{
    /// <summary>
    /// Mutable board state (saved). Cell copies are returned by value; mutations go through internal methods.
    /// Instance ids are allocated monotonically and never reused within this board's lifetime.
    /// </summary>
    public sealed class BoardState
    {
        private readonly Cell[] _cells;
        private readonly Dictionary<int, ItemInstance> _items;
        private readonly Dictionary<int, CellCoord> _itemCoords;
        private int _nextInstanceId;

        /// <summary>Board width in cells.</summary>
        public int Width { get; }

        /// <summary>Board height in cells.</summary>
        public int Height { get; }

        /// <summary>Total cell count (<see cref="Width"/> × <see cref="Height"/>).</summary>
        public int CellCount => Width * Height;

        /// <summary>Next instance id that will be allocated (1-based; 0 is reserved for empty).</summary>
        public int NextInstanceId => _nextInstanceId;

        /// <summary>
        /// Creates an empty board of the given size. All cells start <see cref="CellLock.Open"/>.
        /// </summary>
        /// <param name="width">Board width; must be positive.</param>
        /// <param name="height">Board height; must be positive.</param>
        /// <param name="nextInstanceId">First instance id to allocate; must be ≥ 1.</param>
        public BoardState(int width, int height, int nextInstanceId = 1)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            if (nextInstanceId < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(nextInstanceId));
            }

            Width = width;
            Height = height;
            _nextInstanceId = nextInstanceId;
            _cells = new Cell[width * height];
            _items = new Dictionary<int, ItemInstance>();
            _itemCoords = new Dictionary<int, CellCoord>();

            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = new Cell { Lock = CellLock.Open, ItemInstanceId = 0 };
            }
        }

        /// <summary>Returns a copy of the cell at <paramref name="c"/>.</summary>
        /// <param name="c">Cell coordinate.</param>
        /// <returns>Cell value copy.</returns>
        /// <exception cref="ArgumentOutOfRangeException">When the coordinate is outside the board.</exception>
        public Cell GetCell(CellCoord c)
        {
            EnsureInBounds(c);
            return _cells[c.ToIndex(Width)];
        }

        /// <summary>Looks up a live item by instance id (board items only in v0.1 board scope).</summary>
        /// <param name="instanceId">Instance id.</param>
        /// <returns>The item, or null if unknown.</returns>
        public ItemInstance GetItem(int instanceId)
        {
            if (instanceId == 0)
            {
                return null;
            }

            return _items.TryGetValue(instanceId, out ItemInstance item) ? item : null;
        }

        /// <summary>Tries to read the item occupying <paramref name="c"/>.</summary>
        /// <param name="c">Cell coordinate.</param>
        /// <param name="item">Receives the item when present.</param>
        /// <returns>True when the cell holds an item.</returns>
        public bool TryGetItemAt(CellCoord c, out ItemInstance item)
        {
            item = null;
            if (!IsInBounds(c))
            {
                return false;
            }

            int id = _cells[c.ToIndex(Width)].ItemInstanceId;
            if (id == 0)
            {
                return false;
            }

            return _items.TryGetValue(id, out item);
        }

        /// <summary>Enumerates all live item instances currently on this board.</summary>
        public IEnumerable<ItemInstance> AllInstances
        {
            get
            {
                foreach (KeyValuePair<int, ItemInstance> pair in _items)
                {
                    yield return pair.Value;
                }
            }
        }

        /// <summary>Returns the four orthogonal neighbours that lie on the board.</summary>
        /// <param name="c">Center coordinate.</param>
        public IEnumerable<CellCoord> Neighbours4(CellCoord c)
        {
            CellCoord left = new CellCoord(c.X - 1, c.Y);
            if (IsInBounds(left))
            {
                yield return left;
            }

            CellCoord right = new CellCoord(c.X + 1, c.Y);
            if (IsInBounds(right))
            {
                yield return right;
            }

            CellCoord up = new CellCoord(c.X, c.Y - 1);
            if (IsInBounds(up))
            {
                yield return up;
            }

            CellCoord down = new CellCoord(c.X, c.Y + 1);
            if (IsInBounds(down))
            {
                yield return down;
            }
        }

        /// <summary>Counts empty cells that are not <see cref="CellLock.Blocked"/>.</summary>
        /// <returns>Number of empty, non-blocked cells.</returns>
        public int CountEmptyCells()
        {
            int count = 0;
            for (int i = 0; i < _cells.Length; i++)
            {
                Cell cell = _cells[i];
                if (cell.IsEmpty && cell.Lock != CellLock.Blocked)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Finds an empty non-blocked cell. <see cref="EmptyCellSearch.SpiralNearest"/> and
        /// <see cref="EmptyCellSearch.RowMajor"/> are supported; <see cref="EmptyCellSearch.Random"/> returns false
        /// until a PRNG is wired through GameSession.
        /// </summary>
        /// <param name="near">Origin for spiral search.</param>
        /// <param name="search">Search strategy.</param>
        /// <param name="found">Receives the found coordinate.</param>
        /// <returns>True when an empty cell was found.</returns>
        public bool TryFindEmptyCell(CellCoord near, EmptyCellSearch search, out CellCoord found)
        {
            found = default;
            if (search == EmptyCellSearch.Random)
            {
                return false;
            }

            if (search == EmptyCellSearch.RowMajor)
            {
                for (int i = 0; i < _cells.Length; i++)
                {
                    CellCoord coord = CellCoord.FromIndex(i, Width);
                    if (IsEmptyPlayable(coord))
                    {
                        found = coord;
                        return true;
                    }
                }

                return false;
            }

            // SpiralNearest: check near first, then expanding Chebyshev rings in a stable order.
            if (IsInBounds(near) && IsEmptyPlayable(near))
            {
                found = near;
                return true;
            }

            int maxRadius = Math.Max(Width, Height);
            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        CellCoord candidate = new CellCoord(near.X + dx, near.Y + dy);
                        if (IsInBounds(candidate) && IsEmptyPlayable(candidate))
                        {
                            found = candidate;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>Sets the lock state of a cell (data only; unlock rules live in commands).</summary>
        /// <param name="c">Cell coordinate.</param>
        /// <param name="lockState">New lock state.</param>
        internal void SetLock(CellCoord c, CellLock lockState)
        {
            EnsureInBounds(c);
            int index = c.ToIndex(Width);
            Cell cell = _cells[index];
            cell.Lock = lockState;
            _cells[index] = cell;
        }

        /// <summary>
        /// Places a new item at <paramref name="c"/>, allocating the next instance id.
        /// The target cell must be in bounds and empty.
        /// </summary>
        /// <param name="itemId">Stable content id.</param>
        /// <param name="c">Target cell.</param>
        /// <param name="flags">Initial instance flags.</param>
        /// <returns>Allocated instance id.</returns>
        internal int PlaceNewItem(string itemId, CellCoord c, ItemInstanceFlags flags)
        {
            if (itemId == null)
            {
                throw new ArgumentNullException(nameof(itemId));
            }

            EnsureInBounds(c);
            int index = c.ToIndex(Width);
            if (!_cells[index].IsEmpty)
            {
                throw new InvalidOperationException($"Cell {c} is not empty.");
            }

            int instanceId = _nextInstanceId;
            _nextInstanceId++;

            var item = new ItemInstance(instanceId, itemId, flags, ItemLocation.Board);
            _items.Add(instanceId, item);
            _itemCoords.Add(instanceId, c);

            Cell cell = _cells[index];
            cell.ItemInstanceId = instanceId;
            _cells[index] = cell;
            return instanceId;
        }

        /// <summary>Removes the item at <paramref name="c"/> if present.</summary>
        /// <param name="c">Cell coordinate.</param>
        internal void RemoveItem(CellCoord c)
        {
            EnsureInBounds(c);
            int index = c.ToIndex(Width);
            Cell cell = _cells[index];
            if (cell.IsEmpty)
            {
                return;
            }

            int instanceId = cell.ItemInstanceId;
            _items.Remove(instanceId);
            _itemCoords.Remove(instanceId);
            cell.ItemInstanceId = 0;
            _cells[index] = cell;
        }

        /// <summary>Moves the item at <paramref name="from"/> to an empty cell <paramref name="to"/>.</summary>
        /// <param name="from">Source cell.</param>
        /// <param name="to">Empty destination cell.</param>
        internal void MoveItem(CellCoord from, CellCoord to)
        {
            EnsureInBounds(from);
            EnsureInBounds(to);
            if (from.Equals(to))
            {
                return;
            }

            int fromIndex = from.ToIndex(Width);
            int toIndex = to.ToIndex(Width);
            Cell fromCell = _cells[fromIndex];
            Cell toCell = _cells[toIndex];

            if (fromCell.IsEmpty)
            {
                throw new InvalidOperationException($"Source cell {from} is empty.");
            }

            if (!toCell.IsEmpty)
            {
                throw new InvalidOperationException($"Destination cell {to} is not empty.");
            }

            int instanceId = fromCell.ItemInstanceId;
            fromCell.ItemInstanceId = 0;
            toCell.ItemInstanceId = instanceId;
            _cells[fromIndex] = fromCell;
            _cells[toIndex] = toCell;
            _itemCoords[instanceId] = to;
        }

        /// <summary>Swaps the items at two occupied cells.</summary>
        /// <param name="a">First cell.</param>
        /// <param name="b">Second cell.</param>
        internal void SwapItems(CellCoord a, CellCoord b)
        {
            EnsureInBounds(a);
            EnsureInBounds(b);
            if (a.Equals(b))
            {
                return;
            }

            int aIndex = a.ToIndex(Width);
            int bIndex = b.ToIndex(Width);
            Cell cellA = _cells[aIndex];
            Cell cellB = _cells[bIndex];

            if (cellA.IsEmpty || cellB.IsEmpty)
            {
                throw new InvalidOperationException("Swap requires both cells to hold items.");
            }

            int idA = cellA.ItemInstanceId;
            int idB = cellB.ItemInstanceId;
            cellA.ItemInstanceId = idB;
            cellB.ItemInstanceId = idA;
            _cells[aIndex] = cellA;
            _cells[bIndex] = cellB;
            _itemCoords[idA] = b;
            _itemCoords[idB] = a;
        }

        /// <summary>True when <paramref name="c"/> lies on the board.</summary>
        public bool IsInBounds(CellCoord c)
        {
            return c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        }

        /// <summary>Deep-copies cells, items, coordinates and the next instance id.</summary>
        /// <returns>Independent board clone.</returns>
        public BoardState Clone()
        {
            var clone = new BoardState(Width, Height, _nextInstanceId);
            for (int i = 0; i < _cells.Length; i++)
            {
                clone._cells[i] = _cells[i];
            }

            foreach (KeyValuePair<int, ItemInstance> pair in _items)
            {
                ItemInstance src = pair.Value;
                var copy = new ItemInstance(
                    src.InstanceId,
                    src.ItemId,
                    src.Flags,
                    src.Location,
                    src.ExpiresAtUnixSeconds,
                    src.BoxLayers);
                clone._items.Add(copy.InstanceId, copy);
            }

            foreach (KeyValuePair<int, CellCoord> pair in _itemCoords)
            {
                clone._itemCoords.Add(pair.Key, pair.Value);
            }

            return clone;
        }

        private bool IsEmptyPlayable(CellCoord c)
        {
            Cell cell = _cells[c.ToIndex(Width)];
            return cell.IsEmpty && cell.Lock != CellLock.Blocked;
        }

        private void EnsureInBounds(CellCoord c)
        {
            if (!IsInBounds(c))
            {
                throw new ArgumentOutOfRangeException(nameof(c), c, "Coordinate is outside the board.");
            }
        }
    }
}
