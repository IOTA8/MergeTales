using System;
using System.Collections.Generic;

namespace MergeTales.Core.Chains
{
    /// <summary>Ordered tiers of one item family plus merge rules.</summary>
    public sealed class MergeChain
    {
        private readonly string[] _itemIdsByTier;

        /// <summary>Stable chain id.</summary>
        public string Id { get; }

        /// <summary>Localization key for the chain display name.</summary>
        public string NameKey { get; }

        /// <summary>Item ids ordered by tier; index 0 is tier 1.</summary>
        public IReadOnlyList<string> ItemIdsByTier => _itemIdsByTier;

        /// <summary>Merge rule kind for this chain.</summary>
        public MergeRuleKind Rule { get; }

        /// <summary>Optional unlock condition id that gates order generation; may be null.</summary>
        public string UnlockConditionId { get; }

        /// <summary>Number of tiers in this chain.</summary>
        public int MaxTier => _itemIdsByTier.Length;

        /// <summary>Creates a merge chain from an ordered list of item ids.</summary>
        /// <param name="id">Stable chain id.</param>
        /// <param name="nameKey">Localization key.</param>
        /// <param name="itemIdsByTier">Item ids from tier 1 upward; copied defensively.</param>
        /// <param name="rule">Merge rule kind.</param>
        /// <param name="unlockConditionId">Optional unlock condition id.</param>
        public MergeChain(
            string id,
            string nameKey,
            IReadOnlyList<string> itemIdsByTier,
            MergeRuleKind rule = MergeRuleKind.SameItemNextTier,
            string unlockConditionId = null)
        {
            if (itemIdsByTier == null)
            {
                throw new ArgumentNullException(nameof(itemIdsByTier));
            }

            if (itemIdsByTier.Count == 0)
            {
                throw new ArgumentException("A merge chain must contain at least one tier.", nameof(itemIdsByTier));
            }

            Id = id;
            NameKey = nameKey ?? string.Empty;
            Rule = rule;
            UnlockConditionId = unlockConditionId;

            _itemIdsByTier = new string[itemIdsByTier.Count];
            for (int i = 0; i < itemIdsByTier.Count; i++)
            {
                _itemIdsByTier[i] = itemIdsByTier[i];
            }
        }

        /// <summary>
        /// Looks up the next-tier item id for <paramref name="itemId"/>.
        /// Returns false for unknown items and for the max tier.
        /// </summary>
        /// <param name="itemId">Item id in this chain.</param>
        /// <param name="nextItemId">Receives the next-tier item id when found.</param>
        /// <returns>True when a next tier exists.</returns>
        public bool TryGetNextTier(string itemId, out string nextItemId)
        {
            nextItemId = null;
            if (itemId == null)
            {
                return false;
            }

            for (int i = 0; i < _itemIdsByTier.Length; i++)
            {
                if (_itemIdsByTier[i] != itemId)
                {
                    continue;
                }

                if (i + 1 >= _itemIdsByTier.Length)
                {
                    return false;
                }

                nextItemId = _itemIdsByTier[i + 1];
                return true;
            }

            return false;
        }

        /// <summary>Returns the 0-based tier index for an item id, or -1 if not in this chain.</summary>
        /// <param name="itemId">Item id to find.</param>
        /// <returns>0-based index, or -1.</returns>
        internal int IndexOfItem(string itemId)
        {
            if (itemId == null)
            {
                return -1;
            }

            for (int i = 0; i < _itemIdsByTier.Length; i++)
            {
                if (_itemIdsByTier[i] == itemId)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
