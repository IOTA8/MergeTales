namespace MergeTales.Core.Commands
{
    /// <summary>Undoes the last undoable command (session-scoped; never saved).</summary>
    public readonly struct UndoCommand : ICommand
    {
        /// <inheritdoc />
        public string Name => "undo";
    }
}
