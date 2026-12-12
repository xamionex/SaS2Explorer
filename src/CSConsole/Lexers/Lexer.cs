namespace SaS2Explorer.CSConsole.Lexers
{
    public abstract class Lexer
    {
        public virtual IEnumerable<char> Delimiters => Enumerable.Empty<char>();

        protected abstract Common.Color HighlightColor { get; }

        public string ColorTag => colorTag ?? (colorTag = BuildColorTag(HighlightColor));

        private static string BuildColorTag(Common.Color c)
        {
            // Convert byte fields to hex RRGGBB
            string hex = c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            return "<color=#" + hex + ">";
        }
        private string colorTag;

        public abstract bool TryMatchCurrent(LexerBuilder lexer);
    }
}
