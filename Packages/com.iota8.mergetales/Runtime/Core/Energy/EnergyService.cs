namespace MergeTales.Core.Energy
{
    /// <summary>Integer-only energy regeneration and spend/add (spec 5.6).</summary>
    public sealed class EnergyService : IEnergyService
    {
        /// <inheritdoc />
        public int ApplyRegen(EnergyState state, EnergyConfig config, long nowUnixSeconds)
        {
            if (state == null || config == null)
            {
                return 0;
            }

            if (config.RegenAmount <= 0)
            {
                if (state.Current >= config.MaxEnergy && !config.RegenAboveMaxAllowed)
                {
                    state.LastRegenUnixSeconds = nowUnixSeconds;
                }

                return 0;
            }

            if (state.Current >= config.MaxEnergy && !config.RegenAboveMaxAllowed)
            {
                // Full: anchor follows now; no banked offline time.
                state.LastRegenUnixSeconds = nowUnixSeconds;
                return 0;
            }

            if (nowUnixSeconds < state.LastRegenUnixSeconds)
            {
                // Clock moved backwards: re-anchor, grant nothing.
                state.LastRegenUnixSeconds = nowUnixSeconds;
                return 0;
            }

            long elapsed = nowUnixSeconds - state.LastRegenUnixSeconds;
            long ticks = elapsed / config.RegenIntervalSeconds;
            if (ticks <= 0)
            {
                return 0;
            }

            int previous = state.Current;
            long gainedLong = ticks * (long)config.RegenAmount;

            if (config.RegenAboveMaxAllowed)
            {
                long next = previous + gainedLong;
                state.Current = next > int.MaxValue ? int.MaxValue : (int)next;
                state.LastRegenUnixSeconds += ticks * config.RegenIntervalSeconds;
            }
            else
            {
                long uncapped = previous + gainedLong;
                state.Current = uncapped >= config.MaxEnergy ? config.MaxEnergy : (int)uncapped;
                if (state.Current >= config.MaxEnergy)
                {
                    state.LastRegenUnixSeconds = nowUnixSeconds;
                }
                else
                {
                    // Keep remainder time between ticks.
                    state.LastRegenUnixSeconds += ticks * config.RegenIntervalSeconds;
                }
            }

            return state.Current - previous;
        }

        /// <inheritdoc />
        public bool TrySpend(EnergyState state, EnergyConfig config, int amount, long nowUnixSeconds)
        {
            if (state == null || config == null || amount < 0)
            {
                return false;
            }

            if (amount == 0)
            {
                return true;
            }

            ApplyRegen(state, config, nowUnixSeconds);
            if (state.Current < amount)
            {
                return false;
            }

            bool wasAtOrAboveMax = state.Current >= config.MaxEnergy;
            state.Current -= amount;
            if (wasAtOrAboveMax)
            {
                // Countdown starts at the moment the player drops below max.
                state.LastRegenUnixSeconds = nowUnixSeconds;
            }

            return true;
        }

        /// <inheritdoc />
        public void Add(EnergyState state, EnergyConfig config, int amount, long nowUnixSeconds)
        {
            if (state == null || config == null || amount <= 0)
            {
                return;
            }

            ApplyRegen(state, config, nowUnixSeconds);
            long next = (long)state.Current + amount;
            if (next > int.MaxValue)
            {
                next = int.MaxValue;
            }

            state.Current = (int)next;
            if (!config.RegenAboveMaxAllowed && state.Current > config.MaxEnergy)
            {
                state.Current = config.MaxEnergy;
            }

            if (state.Current >= config.MaxEnergy && !config.RegenAboveMaxAllowed)
            {
                state.LastRegenUnixSeconds = nowUnixSeconds;
            }
        }

        /// <inheritdoc />
        public int SecondsUntilNextRegen(EnergyState state, EnergyConfig config, long nowUnixSeconds)
        {
            if (state == null || config == null)
            {
                return 0;
            }

            if (state.Current >= config.MaxEnergy && !config.RegenAboveMaxAllowed)
            {
                return 0;
            }

            if (nowUnixSeconds < state.LastRegenUnixSeconds)
            {
                return config.RegenIntervalSeconds;
            }

            long elapsed = nowUnixSeconds - state.LastRegenUnixSeconds;
            long rem = elapsed % config.RegenIntervalSeconds;
            if (rem == 0L)
            {
                return config.RegenIntervalSeconds;
            }

            return (int)(config.RegenIntervalSeconds - rem);
        }
    }
}
