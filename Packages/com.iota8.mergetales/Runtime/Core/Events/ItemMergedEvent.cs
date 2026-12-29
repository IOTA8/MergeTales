using MergeTales.Core.Board;

namespace MergeTales.Core.Events
{
    /// <summary>Raised when two items merge into a result at the target cell.</summary>
    public readonly struct ItemMergedEvent : IGameEvent
    {
        /// <summary>Source cell (becomes empty).</summary>
        public readonly CellCoord Source;

        /// <summary>Target cell holding the result.</summary>
        public readonly CellCoord Target;

        /// <summary>Result instance id.</summary>
        public readonly int ResultInstanceId;

        /// <summary>Result item definition id.</summary>
        public readonly string ResultItemId;

        /// <summary>Creates a merge event.</summary>
        public ItemMergedEvent(CellCoord source, CellCoord target, int resultInstanceId, string resultItemId)
        {
            Source = source;
            Target = target;
            ResultInstanceId = resultInstanceId;
            ResultItemId = resultItemId;
        }
    }
}
