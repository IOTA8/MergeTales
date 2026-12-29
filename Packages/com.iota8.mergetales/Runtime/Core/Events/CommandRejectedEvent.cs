using MergeTales.Core.Commands;

namespace MergeTales.Core.Events
{
    /// <summary>Raised when a command is rejected without mutating state.</summary>
    public readonly struct CommandRejectedEvent : IGameEvent
    {
        /// <summary>Stable command name.</summary>
        public readonly string CommandName;

        /// <summary>Typed failure reason.</summary>
        public readonly CommandFailure Reason;

        /// <summary>Creates a command-rejected event.</summary>
        /// <param name="commandName">Command name.</param>
        /// <param name="reason">Failure reason.</param>
        public CommandRejectedEvent(string commandName, CommandFailure reason)
        {
            CommandName = commandName;
            Reason = reason;
        }
    }
}
