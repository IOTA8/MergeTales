namespace MergeTales.Core.Commands
{
    /// <summary>Typed reason when a command is rejected.</summary>
    public enum CommandFailure : byte
    {
        /// <summary>No failure.</summary>
        None = 0,

        /// <summary>Target cell is outside the board or blocked.</summary>
        InvalidCell,

        /// <summary>Source cell has no item.</summary>
        SourceEmpty,

        /// <summary>Cell is locked or otherwise not interactable.</summary>
        CellLocked,

        /// <summary>Item cannot be moved (webbed/boxed).</summary>
        ItemNotMovable,

        /// <summary>Items cannot merge.</summary>
        NotMergeable,

        /// <summary>No empty cell available.</summary>
        BoardFull,

        /// <summary>Insufficient energy.</summary>
        NotEnoughEnergy,

        /// <summary>Generator is still recharging.</summary>
        GeneratorRecharging,

        /// <summary>Insufficient currency.</summary>
        NotEnoughCurrency,

        /// <summary>Order is not ready to complete.</summary>
        OrderNotReady,

        /// <summary>Inventory has no free slot.</summary>
        InventoryFull,

        /// <summary>Undo buffer is empty.</summary>
        NothingToUndo,

        /// <summary>Tutorial blocks this action.</summary>
        TutorialBlocked,

        /// <summary>Referenced content id is unknown.</summary>
        UnknownContent,

        /// <summary>Amount is zero, negative or otherwise out of range.</summary>
        InvalidAmount
    }
}
