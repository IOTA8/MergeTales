using MergeTales.Core.Board;

namespace MergeTales.Core.Commands
{
    /// <summary>Drop (release) a dragged item from one cell onto another.</summary>
    public readonly struct DropCommand : ICommand
    {
        /// <summary>Source cell.</summary>
        public readonly CellCoord From;

        /// <summary>Target cell.</summary>
        public readonly CellCoord To;

        /// <inheritdoc />
        public string Name => "drop";

        /// <summary>Creates a drop command.</summary>
        /// <param name="from">Source cell.</param>
        /// <param name="to">Target cell.</param>
        public DropCommand(CellCoord from, CellCoord to)
        {
            From = from;
            To = to;
        }
    }
}
