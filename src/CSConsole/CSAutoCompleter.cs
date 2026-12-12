using System.Text;
using SaS2Explorer.CSConsole.Lexers;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Widgets.AutoComplete;
using SaS2Explorer.Utility;

namespace SaS2Explorer.CSConsole
{
    public class CSAutoCompleter : ISuggestionProvider
    {
        public InputFieldRef InputField => ConsoleController.Input;

        public bool AnchorToCaretPosition => true;

        bool ISuggestionProvider.AllowNavigation => true;

        public void OnSuggestionClicked(Suggestion suggestion)
        {
            ConsoleController.InsertSuggestionAtCaret(suggestion.UnderlyingValue?.ToString() ?? "");
            UIManager.CloseAutocomplete();
        }

        private readonly HashSet<char> delimiters = [
            '{',
            '}',
            ',',
            ';',
            '<',
            '>',
            '(',
            ')',
            '[',
            ']',
            '=',
            '|',
            '&',
            '?'
        ];

        private readonly List<Suggestion> suggestions = new();

        public void CheckAutocompletes()
        {
            var inputField = InputField?.InputField;
            if (inputField == null)
            {
                UIManager.CloseAutocomplete();
                return;
            }

            if (string.IsNullOrEmpty(inputField.text))
            {
                UIManager.CloseAutocomplete();
                return;
            }

            suggestions.Clear();

            int caret = Math.Max(0, Math.Min(inputField.text.Length - 1, inputField.CaretIndex - 1));
            int startIdx = caret;

            if (char.IsWhiteSpace(inputField.text[caret])
                || delimiters.Contains(inputField.text[caret])
                || (inputField.text.Length > caret + 1 && !char.IsWhiteSpace(inputField.text[caret + 1])))
            {
                UIManager.CloseAutocomplete();
                return;
            }

            while (startIdx > 0)
            {
                startIdx--;
                char c = inputField.text[startIdx];
                if (delimiters.Contains(c) || char.IsWhiteSpace(c))
                {
                    startIdx++;
                    break;
                }
            }
            string input = inputField.text.Substring(startIdx, caret - startIdx + 1);

            // Get MCS completions
            string[] evaluatorCompletions = ConsoleController.GetCompletions(input, out string prefix);

            if (evaluatorCompletions != null && evaluatorCompletions.Any())
            {
                suggestions.AddRange(from completion in evaluatorCompletions
                                     select new Suggestion(GetHighlightString(prefix, completion), completion));
            }

            // Get manual namespace completions
            foreach (string ns in ReflectionUtility.AllNamespaces)
            {
                if (ns.StartsWith(input))
                {
                    string completion = ns.Substring(input.Length, ns.Length - input.Length);
                    suggestions.Add(new Suggestion($"{SignatureHighlighter.GRAY}{ns}{SignatureHighlighter.CLOSE_COLOR}", completion));
                }
            }

            // Get manual keyword completions
            foreach (string kw in KeywordLexer.keywords)
            {
                if (kw.StartsWith(input))
                {
                    string completion = kw.Substring(input.Length, kw.Length - input.Length);
                    suggestions.Add(new Suggestion($"{SignatureHighlighter.keywordBlueHex}{kw}", completion));
                }
            }

            if (suggestions.Any())
            {
                UIManager.OpenAutocomplete(this, suggestions);
            }
            else
            {
                UIManager.CloseAutocomplete();
            }
        }

        private readonly StringBuilder highlightBuilder = new();
        private const string OPEN_HIGHLIGHT = SignatureHighlighter.BLUE;

        private string GetHighlightString(string prefix, string completion)
        {
            highlightBuilder.Clear();
            highlightBuilder.Append(OPEN_HIGHLIGHT);
            highlightBuilder.Append(prefix);
            highlightBuilder.Append(SignatureHighlighter.CLOSE_COLOR);
            highlightBuilder.Append(completion);
            return highlightBuilder.ToString();
        }
    }
}
