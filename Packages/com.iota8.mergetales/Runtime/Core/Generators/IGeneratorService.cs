using MergeTales.Core.Commands;

namespace MergeTales.Core.Generators
{
    /// <summary>Generator spawn validation, spawn apply, and recharge (spec 5.5 / 6.5).</summary>
    public interface IGeneratorService
    {
        /// <summary>Validates whether a generator instance can spawn without mutating state or RNG.</summary>
        /// <param name="session">Owning session (state, content, clock, random).</param>
        /// <param name="generatorInstanceId">Board item instance id of the generator.</param>
        /// <param name="reason">Failure reason when false.</param>
        /// <returns>True when a spawn would succeed.</returns>
        bool CanSpawn(GameSession session, int generatorInstanceId, out CommandFailure reason);

        /// <summary>
        /// Spawns from a generator. Caller must have validated with <see cref="CanSpawn"/>.
        /// Mutates board, energy, charges, and RNG.
        /// </summary>
        /// <param name="session">Owning session.</param>
        /// <param name="generatorInstanceId">Generator instance id.</param>
        /// <returns>Spawn outcome.</returns>
        SpawnResult Spawn(GameSession session, int generatorInstanceId);

        /// <summary>Applies recharge timers for all generator instances on the board.</summary>
        /// <param name="session">Owning session.</param>
        /// <param name="nowUnixSeconds">Current UTC Unix seconds.</param>
        void ApplyRecharge(GameSession session, long nowUnixSeconds);
    }
}
