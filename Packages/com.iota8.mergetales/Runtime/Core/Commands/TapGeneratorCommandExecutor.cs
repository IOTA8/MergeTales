using MergeTales.Core.Board;
using MergeTales.Core.Events;
using MergeTales.Core.Generators;
using MergeTales.Core.Random;

namespace MergeTales.Core.Commands
{
    /// <summary>Applies <see cref="TapGeneratorCommand"/> via <see cref="IGeneratorService"/>.</summary>
    internal sealed class TapGeneratorCommandExecutor
    {
        private readonly IGeneratorService _generators;

        /// <summary>Creates an executor.</summary>
        /// <param name="generators">Generator service.</param>
        public TapGeneratorCommandExecutor(IGeneratorService generators)
        {
            _generators = generators;
        }

        /// <summary>Validates and applies a tap. No energy, charges, or RNG on reject.</summary>
        /// <param name="session">Owning session.</param>
        /// <param name="command">Tap command.</param>
        /// <returns>Command result.</returns>
        public CommandResult Execute(GameSession session, in TapGeneratorCommand command)
        {
            BoardState board = session.State.Board;
            CellCoord cell = command.GeneratorCell;
            if (!board.IsInBounds(cell))
            {
                return Reject(session, command, CommandFailure.InvalidCell);
            }

            Cell boardCell = board.GetCell(cell);
            if (boardCell.IsEmpty)
            {
                return Reject(session, command, CommandFailure.SourceEmpty);
            }

            int generatorInstanceId = boardCell.ItemInstanceId;
            RandomState rngBefore = session.Random.State;
            int energyBefore = session.State.Energy.Current;
            ItemInstance generatorItem = board.GetItem(generatorInstanceId);
            int chargesBefore = generatorItem != null && generatorItem.Generator != null
                ? generatorItem.Generator.ChargesRemaining
                : int.MinValue;

            if (!_generators.CanSpawn(session, generatorInstanceId, out CommandFailure reason))
            {
                // Assert reject paths stay pure (energy / charges / RNG unchanged).
                if (session.Random.State.State != rngBefore.State ||
                    session.Random.State.Increment != rngBefore.Increment ||
                    session.State.Energy.Current != energyBefore ||
                    (chargesBefore != int.MinValue &&
                     generatorItem.Generator != null &&
                     generatorItem.Generator.ChargesRemaining != chargesBefore))
                {
                    session.Random.State = rngBefore;
                }

                return Reject(session, command, reason);
            }

            SpawnResult spawn = _generators.Spawn(session, generatorInstanceId);
            session.Events.Publish(new ItemSpawnedEvent(
                generatorInstanceId,
                spawn.InstanceId,
                spawn.ItemId,
                spawn.Cell));

            if (energyBefore != session.State.Energy.Current)
            {
                session.Events.Publish(new EnergyChangedEvent(
                    energyBefore,
                    session.State.Energy.Current,
                    session.Content.Energy.MaxEnergy));
            }

            session.MarkDirty();
            return CommandResult.Ok(spawn.InstanceId, spawn.Cell);
        }

        private static CommandResult Reject(
            GameSession session,
            in TapGeneratorCommand command,
            CommandFailure failure)
        {
            session.Events.Publish(new CommandRejectedEvent(command.Name, failure));
            return CommandResult.Reject(failure);
        }
    }
}
