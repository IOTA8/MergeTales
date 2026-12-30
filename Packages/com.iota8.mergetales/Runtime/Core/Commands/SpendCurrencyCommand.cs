namespace MergeTales.Core.Commands
{
    /// <summary>
    /// Spends currency through the session. Intended for game-side costs that have no dedicated
    /// command; built-in features spend inside their own commands.
    /// </summary>
    public readonly struct SpendCurrencyCommand : ICommand
    {
        /// <summary>Stable currency id.</summary>
        public readonly string CurrencyId;

        /// <summary>Amount to spend; must be positive.</summary>
        public readonly long Amount;

        /// <inheritdoc />
        public string Name => "spend_currency";

        /// <summary>Creates a spend-currency command.</summary>
        /// <param name="currencyId">Currency id.</param>
        /// <param name="amount">Amount to spend.</param>
        public SpendCurrencyCommand(string currencyId, long amount)
        {
            CurrencyId = currencyId;
            Amount = amount;
        }
    }
}
