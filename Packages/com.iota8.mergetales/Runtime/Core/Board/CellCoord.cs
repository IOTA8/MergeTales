using System;

namespace MergeTales.Core.Board
{
    /// <summary>
    /// Zero-based board coordinate. X grows right, Y grows down (row 0 is the top row).
    /// </summary>
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        /// <summary>Column index (0-based, grows right).</summary>
        public readonly int X;

        /// <summary>Row index (0-based, grows down).</summary>
        public readonly int Y;

        /// <summary>Creates a coordinate at the given column and row.</summary>
        /// <param name="x">Column index.</param>
        /// <param name="y">Row index.</param>
        public CellCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Converts this coordinate to a flat index for a board of the given width.</summary>
        /// <param name="width">Board width in cells.</param>
        /// <returns>Flat index <c>Y * width + X</c>.</returns>
        public int ToIndex(int width)
        {
            return Y * width + X;
        }

        /// <summary>Creates a coordinate from a flat index and board width.</summary>
        /// <param name="index">Flat cell index.</param>
        /// <param name="width">Board width in cells.</param>
        /// <returns>The corresponding coordinate.</returns>
        public static CellCoord FromIndex(int index, int width)
        {
            return new CellCoord(index % width, index / width);
        }

        /// <inheritdoc />
        public bool Equals(CellCoord other)
        {
            return X == other.X && Y == other.Y;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is CellCoord other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return (X * 397) ^ Y;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return $"({X},{Y})";
        }

        /// <summary>Equality operator.</summary>
        public static bool operator ==(CellCoord left, CellCoord right)
        {
            return left.Equals(right);
        }

        /// <summary>Inequality operator.</summary>
        public static bool operator !=(CellCoord left, CellCoord right)
        {
            return !left.Equals(right);
        }
    }
}
