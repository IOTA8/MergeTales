using MergeTales.Core.Generators;

namespace MergeTales.Core.Board
{
    /// <summary>One live item on the board or in inventory (saved).</summary>
    public sealed class ItemInstance
    {
        /// <summary>Monotonic instance id; never reused within a save.</summary>
        public int InstanceId { get; internal set; }

        /// <summary>Stable content id of the item definition.</summary>
        public string ItemId { get; internal set; }

        /// <summary>Runtime flags (webbed, bubbled, boxed).</summary>
        public ItemInstanceFlags Flags { get; internal set; }

        /// <summary>Unix expiry for bubbles; 0 means none.</summary>
        public long ExpiresAtUnixSeconds { get; internal set; }

        /// <summary>Per-instance generator charges / recharge; null when not a generator.</summary>
        public GeneratorInstanceState Generator { get; internal set; }

        /// <summary>Board or inventory location.</summary>
        public ItemLocation Location { get; internal set; }

        /// <summary>Box layer count; 0 means not boxed. Present for save shape; boxed rules land in v0.2.</summary>
        public byte BoxLayers { get; internal set; }

        /// <summary>True when the item is covered by a web and cannot be moved.</summary>
        public bool IsWebbed => (Flags & ItemInstanceFlags.Webbed) != 0;

        /// <summary>Creates an item instance. Prefer <see cref="BoardState"/> mutation APIs in gameplay.</summary>
        /// <param name="instanceId">Allocated instance id.</param>
        /// <param name="itemId">Stable content id.</param>
        /// <param name="flags">Initial flags.</param>
        /// <param name="location">Initial location.</param>
        /// <param name="expiresAtUnixSeconds">Bubble expiry; 0 for none.</param>
        /// <param name="boxLayers">Initial box layers.</param>
        /// <param name="generator">Optional generator instance state.</param>
        public ItemInstance(
            int instanceId,
            string itemId,
            ItemInstanceFlags flags = ItemInstanceFlags.None,
            ItemLocation location = ItemLocation.Board,
            long expiresAtUnixSeconds = 0,
            byte boxLayers = 0,
            GeneratorInstanceState generator = null)
        {
            InstanceId = instanceId;
            ItemId = itemId;
            Flags = flags;
            Location = location;
            ExpiresAtUnixSeconds = expiresAtUnixSeconds;
            BoxLayers = boxLayers;
            Generator = generator;
        }
    }
}
