using System.Net;

namespace EuroCoinDownloader;

/// <summary>
/// Provides lightweight, regex-free HTML parsing utilities for extracting tags, attributes, and inner text.
/// </summary>
public static class HtmlParser
{
    /// <summary>
    /// Scans an HTML document and yields each anchor (<c>&lt;a&gt;</c>) element split into its opening tag and inner HTML content.
    /// </summary>
    /// <param name="html">The raw HTML markup to scan for anchor elements.</param>
    /// <returns>
    /// An <see cref="IEnumerable{T}"/> of tuples where <c>OpenTag</c> is the full opening <c>&lt;a ...&gt;</c> tag
    /// and <c>InnerHtml</c> is the raw markup between <c>&lt;a ...&gt;</c> and <c>&lt;/a&gt;</c>.
    /// </returns>
    public static IEnumerable<(string OpenTag, string InnerHtml)> ExtractAnchorElements(string html)
    {
        int index = 0;
        while (index < html.Length)
        {
            int start = html.IndexOf("<a", index, StringComparison.OrdinalIgnoreCase);
            if (start == -1) yield break;

            int afterName = start + 2;
            if (afterName >= html.Length || (!char.IsWhiteSpace(html[afterName]) && html[afterName] != '>'))
            {
                index = afterName;
                continue;
            }

            int openTagEnd = html.IndexOf('>', afterName);
            if (openTagEnd == -1) yield break;

            int closeTagStart = html.IndexOf("</a>", openTagEnd + 1, StringComparison.OrdinalIgnoreCase);
            if (closeTagStart == -1) yield break;

            string openTag = html.Substring(start, openTagEnd - start + 1);
            string innerHtml = html.Substring(openTagEnd + 1, closeTagStart - openTagEnd - 1);

            yield return (openTag, innerHtml);
            index = closeTagStart + 4;
        }
    }

    /// <summary>
    /// Scans an HTML document and yields all opening or self-closing tags matching the specified element name.
    /// </summary>
    /// <param name="html">The raw HTML markup to search.</param>
    /// <param name="tagName">The HTML tag name to extract (e.g., <c>"img"</c>).</param>
    /// <returns>
    /// An <see cref="IEnumerable{T}"/> of complete tag strings (from <c>&lt;</c> through <c>&gt;</c>) matching <paramref name="tagName"/>.
    /// </returns>
    public static IEnumerable<string> ExtractSelfClosingTags(string html, string tagName)
    {
        string prefix = "<" + tagName;
        int index = 0;

        while (index < html.Length)
        {
            int start = html.IndexOf(prefix, index, StringComparison.OrdinalIgnoreCase);
            if (start == -1) yield break;

            int afterName = start + prefix.Length;
            if (afterName >= html.Length || (!char.IsWhiteSpace(html[afterName]) && html[afterName] != '>' && html[afterName] != '/'))
            {
                index = afterName;
                continue;
            }

            int end = html.IndexOf('>', afterName);
            if (end == -1) yield break;

            yield return html.Substring(start, end - start + 1);
            index = end + 1;
        }
    }

    /// <summary>
    /// Removes all HTML tags from a string, returning only the inner plain-text characters.
    /// </summary>
    /// <param name="input">A string that may contain inline HTML tags (such as <c>&lt;span&gt;</c> or <c>&lt;strong&gt;</c>).</param>
    /// <returns>The plain-text content with all <c>&lt;...&gt;</c> tag sequences stripped out.</returns>
    public static string StripHtmlTags(string input)
    {
        var buffer = new char[input.Length];
        int count = 0;
        bool insideTag = false;

        foreach (char c in input)
        {
            if (c == '<')
            {
                insideTag = true;
            }
            else if (c == '>')
            {
                insideTag = false;
            }
            else if (!insideTag)
            {
                buffer[count++] = c;
            }
        }

        return new string(buffer, 0, count);
    }

    /// <summary>
    /// Extracts and HTML-decodes the value of a specified attribute from a single HTML opening tag.
    /// Supports double-quoted, single-quoted, and unquoted attribute values.
    /// </summary>
    /// <param name="tag">The raw HTML tag string (e.g., <c>&lt;img src="coin.png" alt="1 euro"&gt;</c>).</param>
    /// <param name="attributeName">The case-insensitive name of the attribute to retrieve (e.g., <c>"src"</c>, <c>"href"</c>, or <c>"alt"</c>).</param>
    /// <returns>
    /// The HTML-decoded attribute value if found; otherwise, <see cref="string.Empty"/>.
    /// </returns>
    public static string ExtractAttribute(string tag, string attributeName)
    {
        int searchIndex = 0;

        while (searchIndex < tag.Length)
        {
            int attrIndex = tag.IndexOf(attributeName, searchIndex, StringComparison.OrdinalIgnoreCase);
            if (attrIndex == -1)
                return string.Empty;

            if (attrIndex > 0 && !char.IsWhiteSpace(tag[attrIndex - 1]))
            {
                searchIndex = attrIndex + attributeName.Length;
                continue;
            }

            int pos = attrIndex + attributeName.Length;
            while (pos < tag.Length && char.IsWhiteSpace(tag[pos]))
                pos++;

            if (pos >= tag.Length || tag[pos] != '=')
            {
                searchIndex = pos;
                continue;
            }

            pos++;
            while (pos < tag.Length && char.IsWhiteSpace(tag[pos]))
                pos++;

            if (pos >= tag.Length)
                return string.Empty;

            char quote = tag[pos];
            if (quote == '"' || quote == '\'')
            {
                int valStart = pos + 1;
                int valEnd = tag.IndexOf(quote, valStart);
                if (valEnd == -1)
                    return string.Empty;

                return WebUtility.HtmlDecode(tag.Substring(valStart, valEnd - valStart));
            }
            else
            {
                int valStart = pos;
                while (pos < tag.Length && !char.IsWhiteSpace(tag[pos]) && tag[pos] != '>')
                    pos++;

                return WebUtility.HtmlDecode(tag.Substring(valStart, pos - valStart));
            }
        }

        return string.Empty;
    }
}
