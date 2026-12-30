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

        /// <summary>Reads a cell coordinate written with <see cref="IReplayArgWriter.WriteCell"/>.</summary>
        /// <param name="key">Stable argument name.</param>
        /// <returns>Stored cell.</returns>
        CellCoord ReadCell(string key);
    }
}
