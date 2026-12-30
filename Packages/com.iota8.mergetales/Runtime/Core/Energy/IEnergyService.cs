namespace MergeTales.Core.Energy
{
    /// <summary>Deterministic energy regeneration and spend/add helpers driven by an injected clock value.</summary>
    public interface IEnergyService
    {
        /// <summary>
        /// Applies regeneration up to <paramref name="nowUnixSeconds"/>.
        /// Safe to call any time; deterministic for a given clock.
        /// </summary>
        /// <param name="state">Mutable energy state.</param>
        /// <param name="config">Energy config.</param>
        /// <param name="nowUnixSeconds">Current UTC Unix seconds from <c>IClock</c>.</param>
        /// <returns>Energy gained this call.</returns>
        int ApplyRegen(EnergyState state, EnergyConfig config, long nowUnixSeconds);

        /// <summary>
        /// Applies regen, then spends <paramref name="amount"/> when available.
        /// Spending while at or above max re-anchors the regen timer to now.
        /// </summary>
        /// <param name="state">Mutable energy state.</param>
        /// <param name="config">Energy config.</param>
        /// <param name="amount">Amount to spend; must be ≥ 0.</param>
        /// <param name="nowUnixSeconds">Current UTC Unix seconds.</param>
        /// <returns>True when the spend succeeded.</returns>
        bool TrySpend(EnergyState state, EnergyConfig config, int amount, long nowUnixSeconds);

        /// <summary>
        /// Applies regen, then adds energy. Rewards may exceed <see cref="EnergyConfig.MaxEnergy"/>
        /// only when <see cref="EnergyConfig.RegenAboveMaxAllowed"/> is true (regen itself never exceeds).
        /// </summary>
        /// <param name="state">Mutable energy state.</param>
        /// <param name="config">Energy config.</param>
        /// <param name="amount">Amount to add; negative values are ignored.</param>
        /// <param name="nowUnixSeconds">Current UTC Unix seconds.</param>
        void Add(EnergyState state, EnergyConfig config, int amount, long nowUnixSeconds);

        /// <summary>Seconds until the next regen tick; 0 when full (and regen above max is disallowed).</summary>
        /// <param name="state">Energy state.</param>
        /// <param name="config">Energy config.</param>
        /// <param name="nowUnixSeconds">Current UTC Unix seconds.</param>
        /// <returns>Seconds remaining until the next regen grant.</returns>
        int SecondsUntilNextRegen(EnergyState state, EnergyConfig config, long nowUnixSeconds);
    }
}
