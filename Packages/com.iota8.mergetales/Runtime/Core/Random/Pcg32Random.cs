using System;
using System.Collections.Generic;

namespace MergeTales.Core.Random
{
    /// <summary>PCG32 (XSH-RR). Small, fast, and deterministic across platforms.</summary>
    public sealed class Pcg32Random : IRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private ulong _increment;

        /// <summary>
        /// Creates a PCG32 generator from a seed and stream selector.
        /// Matches the reference <c>pcg32_srandom_r</c> seeding sequence.
        /// </summary>
        /// <param name="seed">Initial state contribution.</param>
        /// <param name="sequence">Stream selector; default 54 matches common reference vectors.</param>
        public Pcg32Random(ulong seed, ulong sequence = 54UL)
        {
            _state = 0UL;
            _increment = (sequence << 1) | 1UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        /// <summary>Creates a generator restored from a saved state.</summary>
        /// <param name="state">Previously saved state.</param>
        public Pcg32Random(RandomState state)
        {
            _state = state.State;
            _increment = state.Increment;
        }

        /// <inheritdoc />
        public RandomState State
        {
            get => new RandomState(_state, _increment);
            set
            {
                _state = value.State;
                _increment = value.Increment;
            }
        }

        /// <inheritdoc />
        public uint NextUInt()
        {
            ulong oldState = _state;
            _state = unchecked(oldState * Multiplier + _increment);
            uint xorShifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
            int rot = (int)(oldState >> 59);
            return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
        }

        /// <inheritdoc />
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    "maxExclusive must be greater than minInclusive.");
            }

            uint bound = (uint)(maxExclusive - minInclusive);
            uint threshold = (uint)(0u - bound) % bound;
            uint sample;
            do
            {
                sample = NextUInt();
            }
            while (sample < threshold);

            return minInclusive + (int)(sample % bound);
        }

        /// <inheritdoc />
        public int NextWeighted(IReadOnlyList<int> weights)
        {
            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }

            if (weights.Count == 0)
            {
                throw new ArgumentException("Weight list must not be empty.", nameof(weights));
            }

            long total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                int w = weights[i];
                if (w < 0)
                {
                    throw new ArgumentException("Weights must be non-negative.", nameof(weights));
                }

                total += w;
                if (total > int.MaxValue)
                {
                    throw new ArgumentException("Weight total must fit in a 32-bit signed integer.", nameof(weights));
                }
            }

            if (total <= 0)
            {
                throw new ArgumentException("At least one weight must be positive.", nameof(weights));
            }

            int pick = NextInt(0, (int)total);
            int cumulative = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                cumulative += weights[i];
                if (pick < cumulative)
                {
                    return i;
                }
            }

            return weights.Count - 1;
        }
    }
}
