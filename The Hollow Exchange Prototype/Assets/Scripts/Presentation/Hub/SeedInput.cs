using System.Text;

namespace HollowExchange.Presentation
{
    /// <summary>The hub's seed field: keeps digits only (at most nine) and reads a seed from 1 upwards. Plain C#.</summary>
    public static class SeedInput
    {
        public const int MaxDigits = 9;

        /// <summary>The text with everything but digits removed, cut to MaxDigits.</summary>
        public static string Filter(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var sb = new StringBuilder();
            foreach (char ch in text)
            {
                if (ch < '0' || ch > '9') continue;
                sb.Append(ch);
                if (sb.Length == MaxDigits) break;
            }
            return sb.ToString();
        }

        /// <summary>True if the text is a seed from 1 upwards (nine digits always fit an int).</summary>
        public static bool TryParse(string text, out int seed)
        {
            seed = 0;
            string digits = Filter(text);
            if (digits.Length == 0 || digits != text) return false;
            seed = int.Parse(digits);
            return seed > 0;
        }
    }
}
