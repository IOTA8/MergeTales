using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using MergeTales.Core.Events;

namespace MergeTales.Core.Commands
{
    /// <summary>Applies <see cref="DropCommand"/> move / merge / swap rules (spec 6.4, D3, D8).</summary>
    internal sealed class DropCommandExecutor : ICommandExecutor<DropCommand>
    {
        private readonly IMergeRule _mergeRule;

        /// <summary>Creates an executor with the default same-item merge rule.</summary>
        public DropCommandExecutor()
            : this(new SameItemMergeRule())
        {
        }

        /// <summary>Creates an executor with a custom merge rule.</summary>
        /// <param name="mergeRule">Merge rule.</param>
        public DropCommandExecutor(IMergeRule mergeRule)
        {
            _mergeRule = mergeRule;
        }

        /// <summary>Validates and applies a drop. Publishes events on success or typed rejection.</summary>
        /// <param name="session">Owning session.</param>
        /// <param name="command">Drop command.</param>
        /// <returns>Command result.</returns>
        public CommandResult Execute(GameSession session, in DropCommand command)
        {
            BoardState board = session.State.Board;
            CellCoord from = command.From;
            CellCoord to = command.To;

            // Same cell: silent reject (view snaps back; no CommandRejectedEvent).
            if (from.Equals(to))
            {
                return CommandResult.Reject(CommandFailure.InvalidCell);
            }

            if (!board.IsInBounds(from) || !board.IsInBounds(to))
            {
                return Reject(session, command, CommandFailure.InvalidCell);
            }

            Cell fromCell = board.GetCell(from);
            Cell toCell = board.GetCell(to);

            if (toCell.Lock == CellLock.Blocked)
            {
                return Reject(session, command, CommandFailure.InvalidCell);
            }

            if (fromCell.IsEmpty)
            {
                return Reject(session, command, CommandFailure.SourceEmpty);
            }

            if (fromCell.Lock == CellLock.Locked || fromCell.Lock == CellLock.Fogged)
            {
                return Reject(session, command, CommandFailure.CellLocked);
            }

            ItemInstance source = board.GetItem(fromCell.ItemInstanceId);
            if (source == null)
            {
                return Reject(session, command, CommandFailure.SourceEmpty);
            }

            if ((source.Flags & ItemInstanceFlags.Webbed) != 0 ||
                (source.Flags & ItemInstanceFlags.Boxed) != 0)
            {
                return Reject(session, command, CommandFailure.ItemNotMovable);
            }

            if (toCell.Lock == CellLock.Locked || toCell.Lock == CellLock.Fogged)
            {
                return Reject(session, command, CommandFailure.CellLocked);
            }

            // Empty open (or fogged already rejected): move.
            if (toCell.IsEmpty)
            {
                if (toCell.Lock != CellLock.Open)
                {
                    return Reject(session, command, CommandFailure.CellLocked);
                }

                board.MoveItem(from, to);
                session.Events.Publish(new ItemMovedEvent(from, to, source.InstanceId));
                session.MarkDirty();
                return CommandResult.Ok(source.InstanceId, to);
            }

            ItemInstance target = board.GetItem(toCell.ItemInstanceId);
            if (target == null)
            {
                return Reject(session, command, CommandFailure.InvalidCell);
            }

            MergeOutcome merge = _mergeRule.Evaluate(source, target, session.Content);
            if (merge.CanMerge)
            {
                return ApplyMerge(session, from, to, merge.ResultItemId);
            }

            // Max-tier identical: D3 swap (merge rule returned None).
            if (source.ItemId == target.ItemId)
            {
                return TrySwap(session, from, to, source);
            }

            // Different item: swap if target is movable and open.
            if ((target.Flags & ItemInstanceFlags.Webbed) != 0 ||
                (target.Flags & ItemInstanceFlags.Boxed) != 0)
            {
                return Reject(session, command, CommandFailure.ItemNotMovable);
            }

            return TrySwap(session, from, to, source);
        }

        private static CommandResult ApplyMerge(
            GameSession session,
            CellCoord from,
            CellCoord to,
            string resultItemId)
        {
            BoardState board = session.State.Board;
            board.RemoveItem(from);
            board.RemoveItem(to);
            int resultId = board.PlaceNewItem(resultItemId, to, ItemInstanceFlags.None);

            session.Events.Publish(new ItemMergedEvent(from, to, resultId, resultItemId));
            UnlockAdjacentLocked(session, to);
            session.MarkDirty();
            return CommandResult.Ok(resultId, to);
        }

        private static CommandResult TrySwap(
            GameSession session,
            CellCoord from,
            CellCoord to,
            ItemInstance source)
        {
            BoardState board = session.State.Board;
            board.SwapItems(from, to);
            session.Events.Publish(new ItemsSwappedEvent(from, to));
            session.MarkDirty();
            return CommandResult.Ok(source.InstanceId, to);
        }

        private static void UnlockAdjacentLocked(GameSession session, CellCoord mergeCell)
        {
            BoardState board = session.State.Board;
            foreach (CellCoord neighbour in board.Neighbours4(mergeCell))
            {
                Cell cell = board.GetCell(neighbour);
                if (cell.Lock != CellLock.Locked)
                {
                    continue;
                }

                board.SetLock(neighbour, CellLock.Open);
                session.Events.Publish(new CellUnlockedEvent(neighbour));
            }
        }

        private static CommandResult Reject(GameSession session, in DropCommand command, CommandFailure failure)
        {
            session.Events.Publish(new CommandRejectedEvent(command.Name, failure));
            return CommandResult.Reject(failure);
        }
    }
}
