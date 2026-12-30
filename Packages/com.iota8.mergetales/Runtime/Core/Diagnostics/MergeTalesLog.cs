using System;

namespace MergeTales.Core.Diagnostics
{
    /// <summary>
    /// Process-wide diagnostics façade (allowed static mutable state per P7).
    /// Set <see cref="Logger"/> once at startup; Core never calls Unity logging APIs.
    /// </summary>
    public static class MergeTalesLog
    {
        /// <summary>Minimum level that will be forwarded to <see cref="Logger"/>.</summary>
        public static LogLevel MinimumLevel { get; set; } = LogLevel.Info;

        /// <summary>Active logger sink; null means messages are discarded.</summary>
        public static IMergeTalesLogger Logger { get; set; }

        /// <summary>Logs an informational message.</summary>
        /// <param name="category">Category.</param>
        /// <param name="message">Message.</param>
        public static void Info(string category, string message)
        {
            Write(LogLevel.Info, category, message, null);
        }

        /// <summary>Logs a warning.</summary>
        /// <param name="category">Category.</param>
        /// <param name="message">Message.</param>
        public static void Warning(string category, string message)
        {
            Write(LogLevel.Warning, category, message, null);
        }

        /// <summary>Logs an error.</summary>
        /// <param name="category">Category.</param>
        /// <param name="message">Message.</param>
        /// <param name="ex">Optional exception.</param>
        public static void Error(string category, string message, Exception ex = null)
        {
            Write(LogLevel.Error, category, message, ex);
        }

        private static void Write(LogLevel level, string category, string message, Exception exception)
        {
            if (level < MinimumLevel)
            {
                return;
            }

            IMergeTalesLogger logger = Logger;
            if (logger == null)
            {
                return;
            }

            logger.Log(level, category, message, exception);
        }
    }
}
