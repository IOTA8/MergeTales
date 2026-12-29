using System;

namespace MergeTales.Core.Time
{
    /// <summary>
    /// Production clock. This is the only Core type allowed to read real wall time.
    /// </summary>
    public sealed class SystemClock : IClock
    {
        /// <inheritdoc />
        public long UtcNowUnixSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
