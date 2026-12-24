namespace RSTGameTranslation.Learning
{
    /// <summary>What reading the screen has to know about the language being learned.</summary>
    /// <param name="Spaces">Words are separated by spaces (not so in Chinese and Japanese).</param>
    /// <param name="English">A lone lower-case L is a misread "I".</param>
    public sealed record ScriptRules(bool Spaces, bool English)
    {
        public static ScriptRules For(string isoCode) => new(isoCode is not ("zh" or "ja"), isoCode == "en");
    }
}
