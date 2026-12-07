using System.Globalization;

namespace Blackglass.Clip;

/// <summary>
/// A small log of what the app did, one file per day, in the CMTrace format. It records events
/// only. What was copied is never written to it, because copies include passwords.
/// </summary>
internal static class EventLog
{
    public const int Information = 1;
    public const int Warning = 2;
    public const int Error = 3;

    private const int DaysKept = 14;
    private static readonly Lock Gate = new();

    public static string Folder => Path.Combine(Settings.Folder, "Logs");

    public static void Write(string message, int type = Information)
    {
        DateTime now = DateTime.Now;
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"<![LOG[{message}]LOG]!><time=\"{now:HH:mm:ss.fff}+000\" date=\"{now:MM-dd-yyyy}\" component=\"Clip\" context=\"\" type=\"{type}\" thread=\"{Environment.CurrentManagedThreadId}\" file=\"\">");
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

    public static void DeleteOldFiles()
    {
        try
        {
            foreach (string file in Directory.EnumerateFiles(Folder, "Clip-*.log"))
            {
                if (File.GetLastWriteTime(file) < DateTime.Now.AddDays(-DaysKept))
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
