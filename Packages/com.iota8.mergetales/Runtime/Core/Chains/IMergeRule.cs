using MergeTales.Core.Board;

namespace MergeTales.Core.Chains
{
    /// <summary>Pluggable merge rule evaluated during drop resolution.</summary>
    public interface IMergeRule
    {
        /// <summary>Evaluates whether <paramref name="source"/> can merge into <paramref name="target"/>.</summary>
        /// <param name="source">Dragged item.</param>
        /// <param name="target">Item under the drop cell.</param>
        /// <param name="content">Content catalogue.</param>
        /// <returns>Merge outcome.</returns>
        MergeOutcome Evaluate(ItemInstance source, ItemInstance target, ContentDatabase content);
    }
}
