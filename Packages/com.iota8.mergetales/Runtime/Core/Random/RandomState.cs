namespace MergeTales.Core.Random
{
    /// <summary>Serializable PCG32 internal state (saved with the session).</summary>
    public struct RandomState
    {
        /// <summary>PCG32 state register.</summary>
        public ulong State;

        /// <summary>PCG32 stream increment (must be odd when live).</summary>
        public ulong Increment;

        /// <summary>Creates a random state snapshot.</summary>
        /// <param name="state">State register.</param>
        /// <param name="increment">Stream increment.</param>
        public RandomState(ulong state, ulong increment)
        {
            State = state;
            Increment = increment;
        }
    }
}
