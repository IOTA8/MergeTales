using MergeTales.Core.Board;

namespace MergeTales.Core.Replay
{
    /// <summary>Value type of a recorded replay argument.</summary>
    public enum ReplayArgKind : byte
    {
        /// <summary>64-bit integer.</summary>
        Integer = 0,

        /// <summary>String.</summary>
        String = 1,

        /// <summary>Board cell.</summary>
        Cell = 2
    }

    /// <summary>One named, typed command argument in a replay entry.</summary>
    public readonly struct ReplayArg
    {
        /// <summary>Stable argument name.</summary>
        public readonly string Key;

        /// <summary>Which value field is meaningful.</summary>
        public readonly ReplayArgKind Kind;

        /// <summary>Value when <see cref="Kind"/> is <see cref="ReplayArgKind.Integer"/>.</summary>
        public readonly long Integer;

        /// <summary>Value when <see cref="Kind"/> is <see cref="ReplayArgKind.String"/>; otherwise empty.</summary>
        public readonly string Text;

        /// <summary>Value when <see cref="Kind"/> is <see cref="ReplayArgKind.Cell"/>.</summary>
        public readonly CellCoord Cell;

        internal ReplayArg(string key, ReplayArgKind kind, long integer, string text, CellCoord cell)
        {
            Key = key;
            Kind = kind;
            Integer = integer;
            Text = text ?? string.Empty;
            Cell = cell;
        }
    }
}
