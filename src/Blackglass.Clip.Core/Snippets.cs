namespace Blackglass.Clip.Core;

/// <summary>
/// Pieces of text the user keeps in Settings, to put on the clipboard from the menu: an address,
/// a sign-off, a command. Each is one line.
/// </summary>
public static class Snippets
{
    /// <summary>The most snippets kept, so the menu stays a sensible length.</summary>
    public const int MaxCount = 20;

    /// <summary>Tidies the list typed by the user: no blank lines, no repeats, no more than the limit.</summary>
    public static List<string> Clean(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return [.. lines
            .Select(line => (line ?? string.Empty).Trim())
            .Where(line => line.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Take(MaxCount)];
    }
}
