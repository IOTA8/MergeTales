namespace MergeTales.Core.Events
{
    /// <summary>Raised when a wallet currency balance changes.</summary>
    public readonly struct CurrencyChangedEvent : IGameEvent
    {
        /// <summary>Stable currency id.</summary>
        public readonly string CurrencyId;

        /// <summary>Balance before the change.</summary>
        public readonly long Previous;

        /// <summary>Balance after the change.</summary>
        public readonly long Current;

        /// <summary>Creates a currency-changed event.</summary>
        /// <param name="currencyId">Currency id.</param>
        /// <param name="previous">Previous balance.</param>
        /// <param name="current">New balance.</param>
        public CurrencyChangedEvent(string currencyId, long previous, long current)
        {
            CurrencyId = currencyId;
            Previous = previous;
            Current = current;
        }
    }
}
