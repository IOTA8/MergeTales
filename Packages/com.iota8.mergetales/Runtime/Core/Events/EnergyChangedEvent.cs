namespace MergeTales.Core.Events
{
    /// <summary>Raised when energy current value changes (regen, spend, or grant).</summary>
    public readonly struct EnergyChangedEvent : IGameEvent
    {
        /// <summary>Previous energy amount.</summary>
        public readonly int Previous;

        /// <summary>Current energy amount after the change.</summary>
        public readonly int Current;

        /// <summary>Configured soft max.</summary>
        public readonly int Max;

        /// <summary>Creates an energy-changed event.</summary>
        /// <param name="previous">Previous amount.</param>
        /// <param name="current">New amount.</param>
        /// <param name="max">Configured max.</param>
        public EnergyChangedEvent(int previous, int current, int max)
        {
            Previous = previous;
            Current = current;
            Max = max;
        }
    }
}
