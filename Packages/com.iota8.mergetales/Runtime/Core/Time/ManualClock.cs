namespace MergeTales.Core.Time
{
    /// <summary>Test and simulator clock with explicit advance/set.</summary>
    public sealed class ManualClock : IClock
    {
        /// <inheritdoc />
        public long UtcNowUnixSeconds { get; private set; }

        /// <summary>Creates a clock starting at <paramref name="start"/> Unix seconds.</summary>
        /// <param name="start">Initial UTC Unix seconds.</param>
        public ManualClock(long start)
        {
            UtcNowUnixSeconds = start;
        }

        /// <summary>Advances the clock by <paramref name="seconds"/> (may be negative).</summary>
        /// <param name="seconds">Seconds to add.</param>
        public void Advance(long seconds)
        {
            UtcNowUnixSeconds += seconds;
        }

        /// <summary>Sets the clock to an absolute Unix timestamp.</summary>
        /// <param name="value">UTC Unix seconds.</param>
        public void Set(long value)
        {
            UtcNowUnixSeconds = value;
        }
    }
}
