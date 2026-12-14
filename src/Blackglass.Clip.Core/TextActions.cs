using System.Globalization;
using System.Text;

namespace Blackglass.Clip.Core;

/// <summary>The changes that can be made to copied text.</summary>
public static class TextActions
{
    public static string ToLower(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.ToLower(CultureInfo.CurrentCulture);
    }

    public static string ToUpper(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.ToUpper(CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Gives every word a capital first letter and lower case after it. An apostrophe inside a
    /// word does not start a new one, so "don't" becomes "Don't".
    /// </summary>
    public static string ToProper(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        CultureInfo culture = CultureInfo.CurrentCulture;
        var result = new StringBuilder(text.Length);
        bool inWord = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsLetter(c))
            {
                result.Append(inWord ? char.ToLower(c, culture) : char.ToUpper(c, culture));
                inWord = true;
            }
            else
            {
                // A digit counts as part of a word ("3rd"), and so does an apostrophe between letters.
                inWord = char.IsDigit(c)
                    || (inWord && c is '\'' or '\u2019' && i + 1 < text.Length && char.IsLetter(text[i + 1]));
                result.Append(c);
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Replaces the dashes and hyphens that word processors and chat assistants produce (en dash,
    /// em dash, figure dash, horizontal bar, minus sign and the Unicode hyphens) with the plain
    /// hyphen on the keyboard.
    /// </summary>
    public static string DashesToHyphens(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var result = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            result.Append(c is >= '\u2010' and <= '\u2015' or '\u2212' ? '-' : c);
        }

        return result.ToString();
    }

    /// <summary>
    /// Removes spaces, tabs and line breaks from the start and the end of the text. Lines inside
    /// it are left as they are, because the spaces at the start of a line often mean something.
    /// </summary>
    public static string TrimSpaces(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Trim();
    }

    /// <summary>
    /// Turns a sharing link from SharePoint or Teams into the plain address of the file or folder:
    /// the ":x:/r/" style marker and the query string go, and escaped characters such as %20 are
    /// shown as themselves. Returns false when the text is not a SharePoint link.
    /// </summary>
    public static bool TryCleanSharePointLink(string text, out string cleaned)
    {
        ArgumentNullException.ThrowIfNull(text);
        cleaned = text;
        if (!TryParseWebAddress(text, out Uri? address)
            || !address.Host.EndsWith(".sharepoint.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string path = address.AbsolutePath;

        // The marker is a colon, one letter, a colon, then a one-letter segment: "/:x:/r/".
        if (path.Length >= 7 && path[0] == '/' && path[1] == ':' && char.IsAsciiLetter(path[2]) && path[3] == ':'
            && path[4] == '/' && char.IsAsciiLetter(path[5]) && path[6] == '/')
        {
            path = path[6..];
        }

        cleaned = $"{address.Scheme}://{address.Authority}{Uri.UnescapeDataString(path)}";
        return true;
    }

    /// <summary>
    /// Gives back the real address inside an Outlook Safe Links address. Returns false when the
    /// text is not a Safe Links address.
    /// </summary>
    public static bool TryUnwrapSafeLink(string text, out string unwrapped)
    {
        ArgumentNullException.ThrowIfNull(text);
        unwrapped = text;
        if (!TryParseWebAddress(text, out Uri? address)
            || !address.Host.EndsWith(".safelinks.protection.outlook.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        foreach (string part in address.Query.TrimStart('?').Split('&'))
        {
            if (part.StartsWith("url=", StringComparison.OrdinalIgnoreCase) && part.Length > 4)
            {
                unwrapped = Uri.UnescapeDataString(part[4..].Replace('+', ' '));
                return true;
            }
        }

        return false;
    }

    private static bool TryParseWebAddress(string text, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Uri? address)
    {
        return Uri.TryCreate(text.Trim(), UriKind.Absolute, out address)
            && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp);
    }
}
