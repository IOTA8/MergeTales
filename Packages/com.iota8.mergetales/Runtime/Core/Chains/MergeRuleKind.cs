namespace MergeTales.Core.Chains
{
    /// <summary>How items in a chain merge.</summary>
    public enum MergeRuleKind
    {
        /// <summary>Two identical non-max-tier items merge into the next tier.</summary>
        SameItemNextTier = 0,

        /// <summary>Custom merge rule (resolved by a registered <c>IMergeRule</c>).</summary>
        Custom = 1
    }
}
