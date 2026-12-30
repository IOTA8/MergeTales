using System;
using System.Collections.Generic;
using MergeTales.Core.Board;
using MergeTales.Core.Economy;

namespace MergeTales.Core.Chains
{
    /// <summary>
    /// Immutable content catalogue: items, merge chains and currencies keyed by stable string ids.
    /// Built once at load; rejects duplicate and invalid ids.
    /// </summary>
    public sealed class ContentDatabase
    {
        private readonly Dictionary<string, ItemDefinition> _items;
        private readonly Dictionary<string, MergeChain> _chains;
        private readonly Dictionary<string, CurrencyDefinition> _currencies;

        /// <summary>All item definitions keyed by stable id.</summary>
        public IReadOnlyDictionary<string, ItemDefinition> Items => _items;

        /// <summary>All merge chains keyed by stable id.</summary>
        public IReadOnlyDictionary<string, MergeChain> Chains => _chains;

        /// <summary>All currency definitions keyed by stable id.</summary>
        public IReadOnlyDictionary<string, CurrencyDefinition> Currencies => _currencies;

        /// <summary>
        /// Builds a content database from the given definitions.
        /// Applies <see cref="ItemFlags.MaxTier"/> to the last tier of each chain.
        /// </summary>
        /// <param name="items">Item definitions (may omit MaxTier; it is computed).</param>
        /// <param name="chains">Merge chains referencing those items.</param>
        /// <param name="currencies">Optional currency definitions; empty when null.</param>
        /// <exception cref="ArgumentNullException">When items or chains is null.</exception>
        /// <exception cref="ArgumentException">When ids are invalid, duplicated, or chains reference missing items.</exception>
        public ContentDatabase(
            IReadOnlyList<ItemDefinition> items,
            IReadOnlyList<MergeChain> chains,
            IReadOnlyList<CurrencyDefinition> currencies = null)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (chains == null)
            {
                throw new ArgumentNullException(nameof(chains));
            }

            _items = new Dictionary<string, ItemDefinition>(items.Count);
            _chains = new Dictionary<string, MergeChain>(chains.Count);
            _currencies = new Dictionary<string, CurrencyDefinition>(
                currencies != null ? currencies.Count : 0);

            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinition item = items[i];
                if (item == null)
                {
                    throw new ArgumentException($"Item at index {i} is null.", nameof(items));
                }

                ValidateId(item.Id, "item", nameof(items));
                if (_items.ContainsKey(item.Id))
                {
                    throw new ArgumentException($"Duplicate item id '{item.Id}'.", nameof(items));
                }

                _items.Add(item.Id, item);
            }

            for (int i = 0; i < chains.Count; i++)
            {
                MergeChain chain = chains[i];
                if (chain == null)
                {
                    throw new ArgumentException($"Chain at index {i} is null.", nameof(chains));
                }

                ValidateId(chain.Id, "chain", nameof(chains));
                if (_chains.ContainsKey(chain.Id))
                {
                    throw new ArgumentException($"Duplicate chain id '{chain.Id}'.", nameof(chains));
                }

                IReadOnlyList<string> tierIds = chain.ItemIdsByTier;
                for (int t = 0; t < tierIds.Count; t++)
                {
                    string itemId = tierIds[t];
                    ValidateId(itemId, "chain item", nameof(chains));
                    if (!_items.TryGetValue(itemId, out ItemDefinition item))
                    {
                        throw new ArgumentException(
                            $"Chain '{chain.Id}' references missing item '{itemId}'.",
                            nameof(chains));
                    }

                    if (item.ChainId != chain.Id)
                    {
                        throw new ArgumentException(
                            $"Item '{itemId}' has chain id '{item.ChainId}' but is listed on chain '{chain.Id}'.",
                            nameof(chains));
                    }

                    if (item.Tier != t + 1)
                    {
                        throw new ArgumentException(
                            $"Item '{itemId}' has tier {item.Tier} but is at position {t + 1} on chain '{chain.Id}'.",
                            nameof(chains));
                    }
                }

                _chains.Add(chain.Id, chain);

                string maxTierId = tierIds[tierIds.Count - 1];
                ItemDefinition maxItem = _items[maxTierId];
                if ((maxItem.Flags & ItemFlags.MaxTier) == 0)
                {
                    _items[maxTierId] = maxItem.WithFlags(ItemFlags.MaxTier);
                }
            }

            if (currencies != null)
            {
                for (int i = 0; i < currencies.Count; i++)
                {
                    CurrencyDefinition currency = currencies[i];
                    if (currency == null)
                    {
                        throw new ArgumentException($"Currency at index {i} is null.", nameof(currencies));
                    }

                    ValidateId(currency.Id, "currency", nameof(currencies));
                    if (_currencies.ContainsKey(currency.Id))
                    {
                        throw new ArgumentException(
                            $"Duplicate currency id '{currency.Id}'.",
                            nameof(currencies));
                    }

                    _currencies.Add(currency.Id, currency);
                }
            }
        }

        /// <summary>Looks up a currency by stable id.</summary>
        /// <param name="id">Currency id.</param>
        /// <param name="currency">Receives the definition when found.</param>
        /// <returns>True when the currency exists.</returns>
        public bool TryGetCurrency(string id, out CurrencyDefinition currency)
        {
            if (id == null)
            {
                currency = null;
                return false;
            }

            return _currencies.TryGetValue(id, out currency);
        }

        /// <summary>Looks up an item by stable id.</summary>
        /// <param name="id">Item id.</param>
        /// <param name="item">Receives the definition when found.</param>
        /// <returns>True when the item exists.</returns>
        public bool TryGetItem(string id, out ItemDefinition item)
        {
            if (id == null)
            {
                item = null;
                return false;
            }

            return _items.TryGetValue(id, out item);
        }

        /// <summary>Looks up a merge chain by stable id.</summary>
        /// <param name="id">Chain id.</param>
        /// <param name="chain">Receives the chain when found.</param>
        /// <returns>True when the chain exists.</returns>
        public bool TryGetChain(string id, out MergeChain chain)
        {
            if (id == null)
            {
                chain = null;
                return false;
            }

            return _chains.TryGetValue(id, out chain);
        }

        /// <summary>
        /// Looks up the next-tier item id for <paramref name="itemId"/> via its chain.
        /// Returns false for unknown items and for max-tier items.
        /// </summary>
        /// <param name="itemId">Source item id.</param>
        /// <param name="nextItemId">Receives the next-tier item id when found.</param>
        /// <returns>True when a next tier exists.</returns>
        public bool TryGetNextTier(string itemId, out string nextItemId)
        {
            nextItemId = null;
            if (!TryGetItem(itemId, out ItemDefinition item))
            {
                return false;
            }

            if (!TryGetChain(item.ChainId, out MergeChain chain))
            {
                return false;
            }

            return chain.TryGetNextTier(itemId, out nextItemId);
        }

        private static void ValidateId(string id, string kind, string paramName)
        {
            if (!ContentId.IsValid(id))
            {
                throw new ArgumentException(
                    $"Invalid {kind} id '{id}'. Expected lowercase snake_case ASCII, 1–64 chars [a-z0-9_]+.",
                    paramName);
            }
        }
    }
}
