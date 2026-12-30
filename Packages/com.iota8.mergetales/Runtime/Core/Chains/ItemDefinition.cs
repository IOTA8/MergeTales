namespace MergeTales.Core.Chains
{
    /// <summary>One tier of one chain. Immutable after construction.</summary>
    public sealed class ItemDefinition
    {
        /// <summary>Stable item id (for example <c>item_a_03</c>).</summary>
        public string Id { get; }

        /// <summary>Stable chain id this item belongs to.</summary>
        public string ChainId { get; }

        /// <summary>1-based tier within the chain.</summary>
        public int Tier { get; }

        /// <summary>Localization key for the display name.</summary>
        public string NameKey { get; }

        /// <summary>Sprite key resolved by the content provider.</summary>
        public string SpriteKey { get; }

        /// <summary>Sell value in coins; 0 means unsellable unless flags allow otherwise.</summary>
        public int SellValue { get; }

        /// <summary>Behaviour flags for this item.</summary>
        public ItemFlags Flags { get; }

        /// <summary>Generator definition id when <see cref="ItemFlags.Generator"/> is set; otherwise null or empty.</summary>
        public string GeneratorId { get; }

        /// <summary>Creates an immutable item definition.</summary>
        /// <param name="id">Stable item id.</param>
        /// <param name="chainId">Owning chain id.</param>
        /// <param name="tier">1-based tier.</param>
        /// <param name="nameKey">Localization key.</param>
        /// <param name="spriteKey">Sprite lookup key.</param>
        /// <param name="sellValue">Sell value in coins.</param>
        /// <param name="flags">Item flags.</param>
        /// <param name="generatorId">Optional generator definition id.</param>
        public ItemDefinition(
            string id,
            string chainId,
            int tier,
            string nameKey,
            string spriteKey,
            int sellValue,
            ItemFlags flags,
            string generatorId = null)
        {
            Id = id;
            ChainId = chainId;
            Tier = tier;
            NameKey = nameKey ?? string.Empty;
            SpriteKey = spriteKey ?? string.Empty;
            SellValue = sellValue;
            Flags = flags;
            GeneratorId = generatorId;
        }

        /// <summary>Returns a copy with additional flags applied (used when marking max tier).</summary>
        /// <param name="flags">Flags to OR into the existing set.</param>
        /// <returns>A new definition with the combined flags.</returns>
        internal ItemDefinition WithFlags(ItemFlags flags)
        {
            return new ItemDefinition(
                Id,
                ChainId,
                Tier,
                NameKey,
                SpriteKey,
                SellValue,
                Flags | flags,
                GeneratorId);
        }
    }
}
