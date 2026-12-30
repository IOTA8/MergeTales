namespace MergeTales.Core.Generators
{
    /// <summary>
    /// Per-instance generator state (saved). Plain data only — no service references.
    /// </summary>
    public sealed class GeneratorInstanceState
    {
        /// <summary>Charges left before recharge; ignored when the definition has unlimited charges.</summary>
        public int ChargesRemaining { get; internal set; }

        /// <summary>
        /// Unix seconds when recharge started; 0 when not recharging.
        /// A limited generator with no charges left is always treated as recharging.
        /// </summary>
        public long RechargeStartedUnixSeconds { get; internal set; }

        /// <summary>Creates generator instance state.</summary>
        /// <param name="chargesRemaining">Initial charges.</param>
        /// <param name="rechargeStartedUnixSeconds">Recharge anchor; 0 = not recharging.</param>
        public GeneratorInstanceState(int chargesRemaining, long rechargeStartedUnixSeconds = 0)
        {
            ChargesRemaining = chargesRemaining;
            RechargeStartedUnixSeconds = rechargeStartedUnixSeconds;
        }
    }
}
