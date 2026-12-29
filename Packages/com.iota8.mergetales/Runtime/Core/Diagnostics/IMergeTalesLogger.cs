using System;

namespace MergeTales.Core.Diagnostics
{
    /// <summary>Logger sink used by Core (pure C#; no engine logging APIs).</summary>
    public interface IMergeTalesLogger
    {
        /// <summary>Writes a log entry.</summary>
        /// <param name="level">Severity.</param>
        /// <param name="category">Category such as Board or Events.</param>
        /// <param name="message">Human-readable message.</param>
        /// <param name="exception">Optional exception.</param>
        void Log(LogLevel level, string category, string message, Exception exception = null);
    }
}
