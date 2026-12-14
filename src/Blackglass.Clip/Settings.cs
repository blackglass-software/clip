using System.Text.Json;
using Blackglass.Clip.Core;

namespace Blackglass.Clip;

/// <summary>
/// The user's choices. Loading never fails: a missing or damaged file simply gives the defaults,
/// so bad settings can never stop the app starting. The clipboard history itself is never saved.
/// </summary>
internal sealed class Settings
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>How many copies the history keeps.</summary>
    public int HistorySize { get; set; } = ClipHistory.DefaultCapacity;

    /// <summary>The hotkey that turns the clipboard into plain text, such as "Ctrl+Alt+V". Empty for none.</summary>
    public string PlainTextHotkey { get; set; } = string.Empty;

    /// <summary>True to paste straight after the plain text hotkey, so one press does both.</summary>
    public bool PasteAfterPlainText { get; set; }

    /// <summary>The hotkey that types the clipboard as key presses. Empty for none.</summary>
    public string TypeHotkey { get; set; } = string.Empty;

    /// <summary>True to write the text of each copy to the log. Off unless the user switches it on.</summary>
    public bool LogCopiedText { get; set; }

    /// <summary>Log files older than this many days are deleted.</summary>
    public int LogDaysKept { get; set; } = CopyLog.DefaultDaysKept;

    /// <summary>Programs whose copies are never written to the log, by name, such as "KeePass".</summary>
    public List<string> NeverLogPrograms { get; set; } = [];

    /// <summary>
    /// Programs whose copies are kept even when the program asks for them to be left out, by name,
    /// such as "msrdc". Empty unless the user adds to it.
    /// </summary>
    public List<string> AlwaysKeepPrograms { get; set; } = [];

    /// <summary>The user's own pieces of text, offered in the menu. Kept here as plain text.</summary>
    public List<string> Snippets { get; set; } = [];

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Blackglass",
        "Clip");

    private static string FilePath => Path.Combine(Folder, "settings.json");

    public static Settings Load()
    {
        Settings settings;
        try
        {
            settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            settings = new Settings();
        }

        settings.HistorySize = Math.Clamp(settings.HistorySize, ClipHistory.MinCapacity, ClipHistory.MaxCapacity);
        settings.LogDaysKept = Math.Clamp(settings.LogDaysKept, CopyLog.MinDaysKept, CopyLog.MaxDaysKept);
        settings.NeverLogPrograms = CopyLog.CleanList(settings.NeverLogPrograms ?? []);
        settings.AlwaysKeepPrograms = CopyLog.CleanList(settings.AlwaysKeepPrograms ?? []);
        settings.Snippets = Core.Snippets.Clean(settings.Snippets ?? []);
        settings.PlainTextHotkey ??= string.Empty;
        settings.TypeHotkey ??= string.Empty;
        return settings;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            EventLog.Write($"The settings could not be saved: {e.Message}", EventLog.Warning);
        }
    }
}
