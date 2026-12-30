namespace MergeTales.Core.Commands
{
    /// <summary>
    /// Harness / test command that spends energy through <see cref="GameSession"/>.
    /// Not a player-facing command from spec 6.1 — gameplay spends go through
    /// <c>TapGeneratorCommand</c> (and later order/skip commands) via <c>IEnergyService</c>.
    /// The replay name <c>spend_energy</c> is stable for C5 replay recording.
    /// </summary>
    public readonly struct SpendEnergyCommand : ICommand
    {
        /// <summary>Amount of energy to spend.</summary>
        public readonly int Amount;

        /// <inheritdoc />
        public string Name => "spend_energy";

        /// <summary>Creates a spend-energy command.</summary>
        /// <param name="amount">Amount to spend; must be ≥ 0.</param>
        public SpendEnergyCommand(int amount)
        {
            Amount = amount;
        }
    }
}
