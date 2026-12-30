using System.Collections.Generic;
using MergeTales.Core.Chains;
using MergeTales.Core.Commands;
using MergeTales.Core.Events;

namespace MergeTales.Core.Economy
{
    /// <summary>Content-aware wallet rules shared by command handlers.</summary>
    internal sealed class EconomyService
    {
        private readonly ContentDatabase _content;
        private readonly List<string> _touched = new List<string>(4);
        private readonly List<long> _previous = new List<long>(4);

        public EconomyService(ContentDatabase content)
        {
            _content = content;
        }

        /// <summary>Checks a spend without mutating.</summary>
        public CommandFailure CheckSpend(Wallet wallet, string currencyId, long amount)
        {
            if (!_content.TryGetCurrency(currencyId, out _))
            {
                return CommandFailure.UnknownContent;
            }

            if (amount <= 0)
            {
                return CommandFailure.InvalidAmount;
            }

            return wallet.CanAfford(currencyId, amount) ? CommandFailure.None : CommandFailure.NotEnoughCurrency;
        }

        /// <summary>Spends currency and publishes the change, or returns why it cannot.</summary>
        public CommandFailure Spend(Wallet wallet, string currencyId, long amount, EventBus events)
        {
            CommandFailure failure = CheckSpend(wallet, currencyId, amount);
            if (failure != CommandFailure.None)
            {
                return failure;
            }

            long previous = wallet.Get(currencyId);
            wallet.TrySpend(currencyId, amount);
            events.Publish(new CurrencyChangedEvent(currencyId, previous, wallet.Get(currencyId)));
            return CommandFailure.None;
        }

        /// <summary>Checks every entry of a bundle without mutating.</summary>
        public CommandFailure CheckGrant(IReadOnlyList<Reward> rewards)
        {
            if (rewards == null || rewards.Count == 0)
            {
                return CommandFailure.InvalidAmount;
            }

            for (int i = 0; i < rewards.Count; i++)
            {
                Reward reward = rewards[i];
                // Other kinds need systems that are not available yet; the whole bundle is refused.
                if (reward == null || reward.Kind != RewardKind.Currency || !_content.TryGetCurrency(reward.Id, out _))
                {
                    return CommandFailure.UnknownContent;
                }

                if (reward.Amount <= 0)
                {
                    return CommandFailure.InvalidAmount;
                }
            }

            return CommandFailure.None;
        }

        /// <summary>
        /// Grants a whole bundle or nothing. Publishes one event per changed currency, in first-seen
        /// order, after every balance has been updated.
        /// </summary>
        public CommandFailure Grant(Wallet wallet, IReadOnlyList<Reward> rewards, EventBus events)
        {
            CommandFailure failure = CheckGrant(rewards);
            if (failure != CommandFailure.None)
            {
                return failure;
            }

            _touched.Clear();
            _previous.Clear();
            for (int i = 0; i < rewards.Count; i++)
            {
                _content.TryGetCurrency(rewards[i].Id, out CurrencyDefinition currency);
                if (!_touched.Contains(currency.Id))
                {
                    _touched.Add(currency.Id);
                    _previous.Add(wallet.Get(currency.Id));
                }

                wallet.Add(currency.Id, rewards[i].Amount, currency.MaxAmount);
            }

            for (int i = 0; i < _touched.Count; i++)
            {
                long current = wallet.Get(_touched[i]);
                if (current != _previous[i])
                {
                    events.Publish(new CurrencyChangedEvent(_touched[i], _previous[i], current));
                }
            }

            return CommandFailure.None;
        }
    }
}
