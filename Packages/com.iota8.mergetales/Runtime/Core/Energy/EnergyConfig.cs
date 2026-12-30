namespace MergeTales.Core.Energy
{
    /// <summary>Immutable energy regeneration settings (from content / session config).</summary>
    public sealed class EnergyConfig
    {
        /// <summary>Default: max 100, +1 every 120 seconds, no regen above max.</summary>
        public static EnergyConfig Default { get; } = new EnergyConfig(100, 120, 1, false);

        /// <summary>Soft cap for regeneration; rewards may exceed when allowed.</summary>
        public int MaxEnergy { get; }

        /// <summary>Seconds between each regeneration tick.</summary>
        public int RegenIntervalSeconds { get; }

        /// <summary>Energy granted per regeneration tick.</summary>
        public int RegenAmount { get; }

        /// <summary>
        /// When false, <see cref="IEnergyService.Add"/> caps at <see cref="MaxEnergy"/>.
        /// When true, reward grants via <see cref="IEnergyService.Add"/> may exceed the max.
        /// Regeneration always caps at <see cref="MaxEnergy"/> (spec 5.6).
        /// </summary>
        public bool RegenAboveMaxAllowed { get; }

        /// <summary>Creates an energy config.</summary>
        /// <param name="maxEnergy">Soft cap; must be ≥ 0.</param>
        /// <param name="regenIntervalSeconds">Seconds per regen tick; must be ≥ 1 for regen to run.</param>
        /// <param name="regenAmount">Energy per tick; must be ≥ 0.</param>
        /// <param name="regenAboveMaxAllowed">Whether regeneration may exceed <paramref name="maxEnergy"/>.</param>
        public EnergyConfig(
            int maxEnergy = 100,
            int regenIntervalSeconds = 120,
            int regenAmount = 1,
            bool regenAboveMaxAllowed = false)
        {
            MaxEnergy = maxEnergy < 0 ? 0 : maxEnergy;
            RegenIntervalSeconds = regenIntervalSeconds < 1 ? 1 : regenIntervalSeconds;
            RegenAmount = regenAmount < 0 ? 0 : regenAmount;
            RegenAboveMaxAllowed = regenAboveMaxAllowed;
        }
    }
}
