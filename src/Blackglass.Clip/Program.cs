namespace Blackglass.Clip;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One copy per signed-in session: a second would record every copy twice.
        using var mutex = new Mutex(initiallyOwned: true, @"Local\BlackglassSoftware.Clip", out bool first);
        if (!first)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);
        Application.ThreadException += (_, e) => EventLog.Write($"Unexpected error: {e.Exception}", EventLog.Error);

        using var app = new TrayApp();
        Application.Run(app);
        EventLog.Write("Stopped.");
    }
}
