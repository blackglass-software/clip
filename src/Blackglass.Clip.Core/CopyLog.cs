using System.Globalization;

namespace Blackglass.Clip.Core;

/// <summary>The rules for writing copied text to the log, for people who switch that on.</summary>
public static class CopyLog
{
    /// <summary>Longer copies are cut to this many characters in the log.</summary>
    public const int MaxLoggedLength = 10_000;

    public const int MinDaysKept = 1;
    public const int MaxDaysKept = 365;
    public const int DefaultDaysKept = 30;

    /// <summary>
    /// Makes copied text safe to put inside a log entry: the marker that ends an entry is broken
    /// up so the text cannot end it early, and very long text is cut short with a note of how
    /// much was left out.
    /// </summary>
    public static string Prepare(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string kept = text.Length > MaxLoggedLength
            ? string.Create(CultureInfo.InvariantCulture, $"{text.AsSpan(0, MaxLoggedLength)}... ({text.Length - MaxLoggedLength} more characters not logged)")
            : text;
        return kept.Replace("]LOG]!>", "]LOG] !>", StringComparison.Ordinal);
    }

    /// <summary>
    /// True when <paramref name="program"/> is in the list of programs whose copies are never
    /// logged. Names match with or without ".exe" and in any letter case.
    /// </summary>
    public static bool IsListed(IEnumerable<string> programs, string? program)
    {
        ArgumentNullException.ThrowIfNull(programs);
        string wanted = Normalise(program);
        return wanted.Length > 0 && programs.Any(listed => Normalise(listed).Equals(wanted, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Tidies a list typed by the user: no blanks, no repeats, no ".exe".</summary>
    public static List<string> CleanList(IEnumerable<string> programs)
    {
        ArgumentNullException.ThrowIfNull(programs);
        return [.. programs.Select(Normalise).Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static string Normalise(string? program)
    {
        string name = (program ?? string.Empty).Trim();
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }
}
