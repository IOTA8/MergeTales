namespace MergeTales.Core.Time
{
    /// <summary>Injected clock so Core never reads wall time directly.</summary>
    public interface IClock
    {
        /// <summary>UTC seconds since the Unix epoch.</summary>
        long UtcNowUnixSeconds { get; }
    }
}
