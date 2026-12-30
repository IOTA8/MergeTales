using System;
using MergeTales.Core.Board;

namespace MergeTales.Core.Economy
{
    /// <summary>Immutable currency definition (content).</summary>
    public sealed class CurrencyDefinition
    {
        /// <summary>Stable currency id (e.g. <c>coins</c>).</summary>
        public string Id { get; }

        /// <summary>Localization key for the display name.</summary>
        public string NameKey { get; }

        /// <summary>Icon key resolved by the content provider.</summary>
        public string IconKey { get; }

        /// <summary>Maximum balance; grants are clamped to it. 0 means no cap.</summary>
        public long MaxAmount { get; }

        /// <summary>Creates a currency definition.</summary>
        /// <param name="id">Stable id; must be a valid <see cref="ContentId"/>.</param>
        /// <param name="nameKey">Localization key; null becomes empty.</param>
        /// <param name="iconKey">Icon key; null becomes empty.</param>
        /// <param name="maxAmount">Balance cap; 0 for uncapped.</param>
        /// <exception cref="ArgumentException">When the id is invalid or the cap is negative.</exception>
        public CurrencyDefinition(string id, string nameKey, string iconKey, long maxAmount = 0)
        {
            if (!ContentId.IsValid(id))
            {
                throw new ArgumentException(
                    $"Invalid currency id '{id}'. Expected lowercase snake_case ASCII, 1–64 chars [a-z0-9_]+.",
                    nameof(id));
            }

            if (maxAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAmount), "Max amount must be non-negative.");
            }

            Id = id;
            NameKey = nameKey ?? string.Empty;
            IconKey = iconKey ?? string.Empty;
            MaxAmount = maxAmount;
        }
    }
}
