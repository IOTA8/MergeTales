using MergeTales.Core.Board;

namespace MergeTales.Core.Commands
{
    /// <summary>Reads named command arguments from a replay entry.</summary>
    public interface IReplayArgReader
    {
        /// <summary>Reads a 32-bit integer argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <returns>Stored value.</returns>
        int ReadInt(string key);

        /// <summary>Reads a 64-bit integer argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <returns>Stored value.</returns>
        long ReadLong(string key);

        /// <summary>Reads a string argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <returns>Stored value.</returns>
        string ReadString(string key);

        /// <summary>Reads a cell coordinate argument.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <returns>Stored cell.</returns>
        CellCoord ReadCell(string key);
    }
}
