namespace MergeTales.Core.Diagnostics
{
    /// <summary>Severity levels for <see cref="MergeTalesLog"/>.</summary>
    public enum LogLevel
    {
        /// <summary>Verbose diagnostics.</summary>
        Debug = 0,

        /// <summary>Informational messages.</summary>
        Info = 1,

        /// <summary>Recoverable problems.</summary>
        Warning = 2,

        /// <summary>Failures.</summary>
        Error = 3,

        /// <summary>Logging disabled.</summary>
        Off = 4
    }
}
