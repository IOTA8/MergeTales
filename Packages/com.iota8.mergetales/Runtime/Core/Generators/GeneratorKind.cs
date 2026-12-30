namespace MergeTales.Core.Generators
{
    /// <summary>How a generator produces items.</summary>
    public enum GeneratorKind
    {
        /// <summary>Player tap / command spawns one item.</summary>
        Tap = 0,

        /// <summary>Time-based auto spawn (wired with later tick work).</summary>
        Auto = 1
    }
}
