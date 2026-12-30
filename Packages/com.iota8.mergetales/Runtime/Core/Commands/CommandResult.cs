using MergeTales.Core.Board;

namespace MergeTales.Core.Commands
{
    /// <summary>Result of executing a command. Never throws for invalid player input.</summary>
    public readonly struct CommandResult
    {
        /// <summary>Success or rejected.</summary>
        public readonly CommandStatus Status;

        /// <summary>Failure reason when rejected; <see cref="CommandFailure.None"/> on success.</summary>
        public readonly CommandFailure Failure;

        /// <summary>Primary instance id (merged result, spawned item, moved item).</summary>
        public readonly int PrimaryInstanceId;

        /// <summary>Primary cell associated with the result.</summary>
        public readonly CellCoord PrimaryCell;

        /// <summary>True when <see cref="Status"/> is <see cref="CommandStatus.Success"/>.</summary>
        public bool Succeeded => Status == CommandStatus.Success;

        private CommandResult(CommandStatus status, CommandFailure failure, int instanceId, CellCoord cell)
        {
            Status = status;
            Failure = failure;
            PrimaryInstanceId = instanceId;
            PrimaryCell = cell;
        }

        /// <summary>Creates a successful result.</summary>
        /// <param name="instanceId">Primary instance id.</param>
        /// <param name="cell">Primary cell.</param>
        /// <returns>Success result.</returns>
        public static CommandResult Ok(int instanceId = 0, CellCoord cell = default)
        {
            return new CommandResult(CommandStatus.Success, CommandFailure.None, instanceId, cell);
        }

        /// <summary>Creates a rejected result with a typed failure.</summary>
        /// <param name="reason">Failure reason.</param>
        /// <returns>Rejected result.</returns>
        public static CommandResult Reject(CommandFailure reason)
        {
            return new CommandResult(CommandStatus.Rejected, reason, 0, default);
        }
    }
}
