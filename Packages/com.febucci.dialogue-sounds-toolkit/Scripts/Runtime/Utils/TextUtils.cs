namespace Febucci.DialogueSounds
{
    /// <summary>
    /// provides character classification used by dialogue conditions
    /// </summary>
    public static class TextUtils
    {
        /// <summary>
        /// checks whether a character is a supported control escape
        /// </summary>
        /// <param name="value">the character to inspect</param>
        /// <returns><see langword="true"/> for newline, carriage return, tab, or null</returns>
        public static bool IsCharEscape(char value)
        {
            switch (value)
            {
                case '\n':
                case '\r':
                case '\t':
                case '\0':
                    return true;
                default: 
                    return false;
            }
        }

        /// <summary>
        /// checks whether a character is whitespace other than a supported control escape
        /// </summary>
        /// <param name="value">the character to inspect</param>
        /// <returns><see langword="true"/> for non-escape whitespace</returns>
        public static bool IsCharSpace(char value) =>
            char.IsWhiteSpace(value) && !IsCharEscape(value);

        /// <summary>
        /// checks whether a character is Unicode punctuation
        /// </summary>
        /// <param name="value">the character to inspect</param>
        /// <returns><see langword="true"/> for punctuation</returns>
        public static bool IsCharPunctuation(char value) =>
            char.IsPunctuation(value);
    }
}
