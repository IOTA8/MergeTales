using MergeTales.Core.Board;

namespace MergeTales.Core.Commands
{
    /// <summary>Tap a generator cell to spawn one item (spec 6.5).</summary>
    public readonly struct TapGeneratorCommand : ICommand
    {
        /// <summary>Board cell holding the generator item.</summary>
        public readonly CellCoord GeneratorCell;

        /// <inheritdoc />
        public string Name => "tap_generator";

        /// <summary>Creates a tap-generator command.</summary>
        /// <param name="generatorCell">Generator cell.</param>
        public TapGeneratorCommand(CellCoord generatorCell)
        {
            GeneratorCell = generatorCell;
        }
    }
}
