namespace EuroCoinDownloader;

/// <summary>
/// Parses descriptive text and filenames to extract standardized euro and cent coin denominations.
/// </summary>
public static class DenominationParser
{
    private static readonly HashSet<int> ValidCoinNumbers = new() { 1, 2, 5, 10, 20, 50 };

    /// <summary>
    /// Parses descriptive image text or filenames to identify a valid euro or cent coin denomination
    /// and formats it for alphabetical value sorting.
    /// </summary>
    /// <param name="text">Combined metadata text (such as alt, title, and image filename) describing the coin.</param>
    /// <returns>
    /// A formatted denomination string with a zero-padded two-digit value (e.g., <c>"cent01"</c>, <c>"cent50"</c>, <c>"euro01"</c>, <c>"euro02"</c>),
    /// or <see langword="null"/> if no valid euro coin denomination is detected.
    /// </returns>
    public static string? Parse(string text)
    {
        var tokens = new List<string>();
        int i = 0;

        while (i < text.Length)
        {
            if (char.IsDigit(text[i]))
            {
                int start = i;
                while (i < text.Length && char.IsDigit(text[i]))
                    i++;
                tokens.Add(text.Substring(start, i - start));
            }
            else if (char.IsLetter(text[i]))
            {
                int start = i;
                while (i < text.Length && char.IsLetter(text[i]))
                    i++;
                tokens.Add(text.Substring(start, i - start));
            }
            else
            {
                i++;
            }
        }

        for (int t = 0; t < tokens.Count - 1; t++)
        {
            if (int.TryParse(tokens[t], out int value) && ValidCoinNumbers.Contains(value))
            {
                string next = tokens[t + 1];
                if (next.Equals("euro", StringComparison.OrdinalIgnoreCase) ||
                    next.Equals("euros", StringComparison.OrdinalIgnoreCase))
                {
                    return $"euro{value:D2}";
                }

                if (next.Equals("cent", StringComparison.OrdinalIgnoreCase) ||
                    next.Equals("cents", StringComparison.OrdinalIgnoreCase))
                {
                    return $"cent{value:D2}";
                }
            }
        }

        return null;
    }
}
