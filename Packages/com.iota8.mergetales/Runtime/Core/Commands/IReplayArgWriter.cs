using MergeTales.Core.Board;

namespace MergeTales.Core.Commands
{
    /// <summary>Writes named command arguments into a replay entry.</summary>
    public interface IReplayArgWriter
    {
        /// <summary>Writes a 32-bit integer argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <param name="value">Value.</param>
        void WriteInt(string key, int value);

        /// <summary>Writes a cell coordinate as <c>key.x</c> / <c>key.y</c>.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <param name="cell">Cell coordinate.</param>
        void WriteCell(string key, CellCoord cell);
    }
}
