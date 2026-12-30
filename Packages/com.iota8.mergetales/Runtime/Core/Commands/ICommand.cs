namespace MergeTales.Core.Commands
{
    /// <summary>Player or system action executed by <see cref="GameSession"/>.</summary>
    public interface ICommand
    {
        /// <summary>Stable name for replays and analytics (for example <c>drop</c>).</summary>
        string Name { get; }
    }
}
