using System.Collections.Generic;

namespace MergeTales.Core.Random
{
    /// <summary>Deterministic PRNG used by Core services. State is saved with the session.</summary>
    public interface IRandom
    {
        /// <summary>Returns the next uniform 32-bit value.</summary>
        /// <returns>Uniform <see cref="uint"/>.</returns>
        uint NextUInt();

        /// <summary>
        /// Returns a uniform integer in <c>[minInclusive, maxExclusive)</c> using rejection sampling.
        /// </summary>
        /// <param name="minInclusive">Inclusive lower bound.</param>
        /// <param name="maxExclusive">Exclusive upper bound; must be greater than <paramref name="minInclusive"/>.</param>
        /// <returns>Uniform integer in the requested range.</returns>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary>
        /// Picks an index with probability proportional to <paramref name="weights"/> using integer arithmetic.
        /// </summary>
        /// <param name="weights">Non-negative weights; at least one must be positive.</param>
        /// <returns>Selected index.</returns>
        int NextWeighted(IReadOnlyList<int> weights);

        /// <summary>Gets or sets the full PRNG state for save/restore.</summary>
        RandomState State { get; set; }
    }
}
