namespace MergeTales.Core.Energy
{
    /// <summary>
    /// Mutable energy runtime state (saved). Plain data only — no service references —
    /// so it can be serialized by the Save layer later.
    /// </summary>
    public sealed class EnergyState
    {
        /// <summary>Current energy amount.</summary>
        public int Current { get; internal set; }

        /// <summary>Unix-seconds anchor for the regeneration countdown (remainder kept between ticks).</summary>
        public long LastRegenUnixSeconds { get; internal set; }

        /// <summary>Creates energy state.</summary>
        /// <param name="current">Initial energy.</param>
        /// <param name="lastRegenUnixSeconds">Regeneration anchor.</param>
        public EnergyState(int current, long lastRegenUnixSeconds)
        {
            Current = current;
            LastRegenUnixSeconds = lastRegenUnixSeconds;
        }
    }
}
