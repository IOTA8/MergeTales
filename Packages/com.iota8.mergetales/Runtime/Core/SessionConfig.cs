namespace MergeTales.Core
{
    /// <summary>Runtime session options (undo depth, feature toggles). Built from settings assets later.</summary>
    public sealed class SessionConfig
    {
        /// <summary>Default config: undo depth 1 (D2).</summary>
        public static SessionConfig Default { get; } = new SessionConfig(undoDepth: 1);

        /// <summary>Maximum undo entries kept in memory; never saved. D2 default is 1.</summary>
        public int UndoDepth { get; }

        /// <summary>Creates a session config.</summary>
        /// <param name="undoDepth">Undo depth; clamped to ≥ 0.</param>
        public SessionConfig(int undoDepth = 1)
        {
            UndoDepth = undoDepth < 0 ? 0 : undoDepth;
        }
    }
}
