using MergeTales.Core.Economy;
using MergeTales.Core.Events;

namespace MergeTales.Core.Commands
{
    /// <summary>Applies <see cref="GrantRewardsCommand"/> atomically.</summary>
    internal sealed class GrantRewardsCommandExecutor : ICommandExecutor<GrantRewardsCommand>
    {
        private readonly EconomyService _economy;

        public GrantRewardsCommandExecutor(EconomyService economy)
        {
            _economy = economy;
        }

        public CommandResult Execute(GameSession session, in GrantRewardsCommand command)
        {
            CommandFailure failure = _economy.Grant(session.State.Wallet, command.Rewards, session.Events);
            if (failure != CommandFailure.None)
            {
                session.Events.Publish(new CommandRejectedEvent(command.Name, failure));
                return CommandResult.Reject(failure);
            }

            return CommandResult.Ok();
        }
    }

    /// <summary>Applies <see cref="SpendCurrencyCommand"/>.</summary>
    internal sealed class SpendCurrencyCommandExecutor : ICommandExecutor<SpendCurrencyCommand>
    {
        private readonly EconomyService _economy;

        public SpendCurrencyCommandExecutor(EconomyService economy)
        {
            _economy = economy;
        }

        public CommandResult Execute(GameSession session, in SpendCurrencyCommand command)
        {
            CommandFailure failure = _economy.Spend(session.State.Wallet, command.CurrencyId, command.Amount, session.Events);
            if (failure != CommandFailure.None)
            {
                session.Events.Publish(new CommandRejectedEvent(command.Name, failure));
                return CommandResult.Reject(failure);
            }

            return CommandResult.Ok();
        }
    }
}
