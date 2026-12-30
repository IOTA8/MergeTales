namespace MergeTales.Core.Economy
{
    /// <summary>One entry in a reward bundle (immutable).</summary>
    public sealed class Reward
    {
        /// <summary>Reward kind.</summary>
        public RewardKind Kind { get; }

        /// <summary>Currency id or item id depending on <see cref="Kind"/>.</summary>
        public string Id { get; }

        /// <summary>Amount to grant; must be positive.</summary>
        public int Amount { get; }

        /// <summary>Creates a reward entry.</summary>
        /// <param name="kind">Reward kind.</param>
        /// <param name="id">Stable content id; null becomes empty.</param>
        /// <param name="amount">Amount.</param>
        public Reward(RewardKind kind, string id, int amount)
        {
            Kind = kind;
            Id = id ?? string.Empty;
            Amount = amount;
        }
    }
}
