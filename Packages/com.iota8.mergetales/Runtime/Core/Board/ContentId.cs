namespace MergeTales.Core.Board
{
    /// <summary>
    /// Validates stable content ids: lowercase snake_case ASCII, 1–64 characters matching <c>[a-z0-9_]+</c>.
    /// </summary>
    public static class ContentId
    {
        /// <summary>Minimum allowed id length.</summary>
        public const int MinLength = 1;

        /// <summary>Maximum allowed id length.</summary>
        public const int MaxLength = 64;

        /// <summary>
        /// Returns true when <paramref name="id"/> is non-null and matches the stable id rules.
        /// </summary>
        /// <param name="id">Candidate content id.</param>
        /// <returns>True if valid; otherwise false.</returns>
        public static bool IsValid(string id)
        {
            if (id == null)
            {
                return false;
            }

            int length = id.Length;
            if (length < MinLength || length > MaxLength)
            {
                return false;
            }

            for (int i = 0; i < length; i++)
            {
                char c = id[i];
                bool isDigit = c >= '0' && c <= '9';
                bool isLower = c >= 'a' && c <= 'z';
                bool isUnderscore = c == '_';
                if (!isDigit && !isLower && !isUnderscore)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
