namespace MergeTales.Core.Chains
{
    /// <summary>Result of evaluating whether two items can merge.</summary>
    public readonly struct MergeOutcome
    {
        /// <summary>True when the items can merge.</summary>
        public readonly bool CanMerge;

        /// <summary>Resulting item definition id when <see cref="CanMerge"/> is true.</summary>
        public readonly string ResultItemId;

        /// <summary>Optional bonus spawn item id; may be null.</summary>
        public readonly string BonusItemId;

        /// <summary>Creates a merge outcome.</summary>
        /// <param name="canMerge">Whether merge is allowed.</param>
        /// <param name="resultItemId">Result item id.</param>
        /// <param name="bonusItemId">Optional bonus item id.</param>
        public MergeOutcome(bool canMerge, string resultItemId, string bonusItemId = null)
        {
            CanMerge = canMerge;
            ResultItemId = resultItemId;
            BonusItemId = bonusItemId;
        }

        /// <summary>No merge.</summary>
        public static MergeOutcome None => new MergeOutcome(false, null, null);

        /// <summary>Successful merge into <paramref name="resultItemId"/>.</summary>
        /// <param name="resultItemId">Next-tier (or freed) result id.</param>
        /// <returns>Merge outcome.</returns>
        public static MergeOutcome Merge(string resultItemId)
        {
            return new MergeOutcome(true, resultItemId, null);
        }
    }
}
