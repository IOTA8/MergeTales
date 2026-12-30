using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MergeTales.Core.Economy
{
    /// <summary>
    /// Runtime currency balances (saved). Balances are non-negative integers; zero balances are not stored.
    /// Mutation goes through session commands.
    /// </summary>
    public sealed class Wallet
    {
        private readonly Dictionary<string, long> _amounts = new Dictionary<string, long>(StringComparer.Ordinal);

        /// <summary>Creates an empty wallet.</summary>
        public Wallet()
        {
        }

        /// <summary>Restores a wallet from saved balances.</summary>
        /// <param name="balances">Balances by currency id.</param>
        /// <exception cref="ArgumentException">When an id is missing or a balance is negative.</exception>
        public Wallet(IEnumerable<KeyValuePair<string, long>> balances)
        {
            if (balances == null)
            {
                throw new ArgumentNullException(nameof(balances));
            }

            foreach (KeyValuePair<string, long> pair in balances)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value < 0)
                {
                    throw new ArgumentException($"Invalid balance for currency '{pair.Key}'.", nameof(balances));
                }

                if (pair.Value > 0)
                {
                    _amounts[pair.Key] = pair.Value;
                }
            }
        }

        /// <summary>Returns the balance for <paramref name="currencyId"/>, or 0 when absent.</summary>
        /// <param name="currencyId">Stable currency id.</param>
        /// <returns>Non-negative balance.</returns>
        public long Get(string currencyId)
        {
            return currencyId != null && _amounts.TryGetValue(currencyId, out long value) ? value : 0L;
        }

        /// <summary>True when the wallet holds at least <paramref name="amount"/>.</summary>
        /// <param name="currencyId">Stable currency id.</param>
        /// <param name="amount">Required amount; negative amounts are never affordable.</param>
        /// <returns>True when affordable.</returns>
        public bool CanAfford(string currencyId, long amount)
        {
            return amount >= 0 && Get(currencyId) >= amount;
        }

        /// <summary>Copies the balances, enumerated in ordinal currency id order for deterministic saves.</summary>
        /// <returns>Independent, read-only snapshot.</returns>
        public IReadOnlyDictionary<string, long> Snapshot()
        {
            return new ReadOnlyDictionary<string, long>(new SortedDictionary<string, long>(_amounts, StringComparer.Ordinal));
        }

        /// <summary>Adds to a balance, clamping to <paramref name="maxAmount"/>.</summary>
        /// <returns>New balance.</returns>
        internal long Add(string currencyId, long amount, long maxAmount = 0)
        {
            if (currencyId == null)
            {
                throw new ArgumentNullException(nameof(currencyId));
            }

            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            long current = Get(currencyId);
            if (amount == 0)
            {
                return current;
            }

            long cap = maxAmount > 0 ? maxAmount : long.MaxValue;
            // A restored balance above a lowered cap is kept; adding never reduces a balance.
            long next = current >= cap ? current : (amount >= cap - current ? cap : current + amount);
            _amounts[currencyId] = next;
            return next;
        }

        internal bool TrySpend(string currencyId, long amount)
        {
            if (!CanAfford(currencyId, amount))
            {
                return false;
            }

            if (amount == 0)
            {
                return true;
            }

            long next = Get(currencyId) - amount;
            if (next == 0)
            {
                _amounts.Remove(currencyId);
            }
            else
            {
                _amounts[currencyId] = next;
            }

            return true;
        }

        internal Wallet Clone() => new Wallet(_amounts);
    }
}
