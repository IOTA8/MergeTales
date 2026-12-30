namespace MergeTales.Core.Economy
{
    /// <summary>Kind of a <see cref="Reward"/>.</summary>
    public enum RewardKind
    {
        /// <summary>Currency; <see cref="Reward.Id"/> is a currency id.</summary>
        Currency = 0,

        /// <summary>Item; <see cref="Reward.Id"/> is an item id. Not grantable yet.</summary>
        Item = 1,

        /// <summary>Energy. Not grantable yet.</summary>
        Energy = 2,

        /// <summary>Decoration token. Not grantable yet.</summary>
        DecorationToken = 3,

        /// <summary>Inventory slot. Not grantable yet.</summary>
        InventorySlot = 4
    }
}
