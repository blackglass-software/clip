using System.Globalization;

namespace Blackglass.Clip;

/// <summary>
/// The app's log, one file per day, in the CMTrace format. It always records what the app did.
/// It records what was copied only when the user has switched that on in Settings.
/// </summary>
internal static class EventLog
{
    public const int Information = 1;
    public const int Warning = 2;
    public const int Error = 3;

    /// <summary>The component given to entries that hold copied text, so they can be filtered.</summary>
    public const string CopyComponent = "Copy";

    private static readonly Lock Gate = new();

    public static string Folder => Path.Combine(Settings.Folder, "Logs");

    public static void Write(string message, int type = Information, string component = "Clip", string context = "")
    {
        DateTime now = DateTime.Now;
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"<![LOG[{message}]LOG]!><time=\"{now:HH:mm:ss.fff}+000\" date=\"{now:MM-dd-yyyy}\" component=\"{component}\" context=\"{context.Replace('"', '\'')}\" type=\"{type}\" thread=\"{Environment.CurrentManagedThreadId}\" file=\"\">");
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(Path.Combine(Folder, $"Clip-{now:yyyy-MM-dd}.log"), line + Environment.NewLine);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A log that cannot be written must never stop the app.
        }
    }

    public static void DeleteFilesOlderThan(int days)
    {
        try
        {
            foreach (string file in Directory.EnumerateFiles(Folder, "Clip-*.log"))
            {
                if (File.GetLastWriteTime(file) < DateTime.Now.AddDays(-days))
                {
                    File.Delete(file);
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
