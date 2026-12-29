namespace MergeTales.Core.Commands
{
    /// <summary>Outcome status of a command execution.</summary>
    public enum CommandStatus : byte
    {
        /// <summary>Command applied successfully.</summary>
        Success = 0,

        /// <summary>Command rejected; state unchanged.</summary>
        Rejected = 1
    }
}
