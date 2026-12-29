namespace MergeTales.Core.Commands
{
    /// <summary>Explicit time advance for simulator and replay tools. Normal ticks are not commands.</summary>
    public readonly struct TickCommand : ICommand
    {
        /// <inheritdoc />
        public string Name => "tick";
    }
}
