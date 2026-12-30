using MergeTales.Core.Board;

namespace MergeTales.Core.Commands
{
    /// <summary>Writes named command arguments into a replay entry.</summary>
    public interface IReplayArgWriter
    {
        /// <summary>Writes an integer argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <param name="value">Value.</param>
        void WriteInt(string key, long value);

        /// <summary>Writes a string argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <param name="value">Value; null is stored as empty.</param>
        void WriteString(string key, string value);

        /// <summary>Writes a cell coordinate argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <param name="cell">Cell coordinate.</param>
        void WriteCell(string key, CellCoord cell);
    }
}
