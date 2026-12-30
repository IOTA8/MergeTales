using MergeTales.Core.Board;

namespace MergeTales.Core.Chains
{
    /// <summary>
    /// Default merge rule: two identical non-max-tier items merge into the next tier.
    /// Max-tier identical pairs do not merge (D3: they swap instead, handled by drop).
    /// Merging onto a webbed matching item yields the next tier (or same id at max) without the web.
    /// </summary>
    public sealed class SameItemMergeRule : IMergeRule
    {
        /// <inheritdoc />
        public MergeOutcome Evaluate(ItemInstance source, ItemInstance target, ContentDatabase content)
        {
            if (source == null || target == null || content == null)
            {
                return MergeOutcome.None;
            }

            if (source.ItemId != target.ItemId)
            {
                return MergeOutcome.None;
            }

            // Bubbled items cannot merge (v0.2); still guard the flag if present.
            if ((source.Flags & ItemInstanceFlags.Bubbled) != 0 ||
                (target.Flags & ItemInstanceFlags.Bubbled) != 0)
            {
                return MergeOutcome.None;
            }

            bool targetWebbed = (target.Flags & ItemInstanceFlags.Webbed) != 0;
            if (content.TryGetNextTier(source.ItemId, out string nextId))
            {
                return MergeOutcome.Merge(nextId);
            }

            // Max tier: only "merge" when freeing a webbed twin (result stays max tier, unwebbed).
            if (targetWebbed)
            {
                return MergeOutcome.Merge(source.ItemId);
            }

            return MergeOutcome.None;
        }
    }
}
