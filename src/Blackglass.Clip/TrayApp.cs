using System.Reflection;
using Blackglass.Clip.Core;

namespace Blackglass.Clip;

/// <summary>The icon in the notification area, its menu, and everything the menu does.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private const int PlainTextHotkeyId = 1;
    private const int TypeHotkeyId = 2;
    private const int TypeDelaySeconds = 3;

    private readonly Settings _settings = Settings.Load();
    private readonly ClipHistory _history;
    private readonly ClipboardWatcher _watcher = new();
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private readonly System.Windows.Forms.Timer _settle = new() { Interval = 60 };
    private readonly System.Windows.Forms.Timer _typeDelay = new() { Interval = TypeDelaySeconds * 1000 };
    private SettingsForm? _settingsForm;
    private bool _paused;
    private bool _typing;

    public TrayApp()
    {
        _history = new ClipHistory(_settings.HistorySize);

        using (Stream stream = typeof(TrayApp).Assembly.GetManifestResourceStream("app.ico")!)
        {
            _icon = new NotifyIcon
            {
                Icon = new Icon(stream, SystemInformation.SmallIconSize),
                Text = "Blackglass Clip",
                ContextMenuStrip = _menu,
                Visible = true,
            };
        }

        _menu.Opening += (_, _) => BuildMenu();
        _menu.Opened += (_, _) => KeepMenuOffTheTaskbar();
        _icon.MouseUp += OnIconMouseUp;
        _watcher.ClipboardChanged += (_, _) => { _settle.Stop(); _settle.Start(); };
        _watcher.HotkeyPressed += OnHotkeyPressed;
        _settle.Tick += (_, _) => { _settle.Stop(); Capture(log: true); };
        _typeDelay.Tick += (_, _) => { _typeDelay.Stop(); TypeClipboard(); };

        BuildMenu();
        ApplyHotkeys(announceFailures: true);
        Capture(log: false);
        EventLog.DeleteFilesOlderThan(_settings.LogDaysKept);
        EventLog.Write($"Started, version {AppVersion}.");
    }

    public static string AppVersion =>
        typeof(TrayApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _icon.Visible = false;
            _icon.Dispose();
            _menu.Dispose();
            _settle.Dispose();
            _typeDelay.Dispose();
            _watcher.Dispose();
            _settingsForm?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>A left click opens the same menu as a right click.</summary>
    private void OnIconMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(_icon, null);
        }
    }

    /// <summary>
    /// Windows Forms places the menu at the pointer, which for an icon on the taskbar puts the menu
    /// over the taskbar. This moves it into the part of the screen the taskbar does not use.
    /// </summary>
    private void KeepMenuOffTheTaskbar()
    {
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Rectangle bounds = _menu.Bounds;
        int x = Math.Clamp(bounds.X, area.Left, Math.Max(area.Left, area.Right - bounds.Width));
        int y = Math.Clamp(bounds.Y, area.Top, Math.Max(area.Top, area.Bottom - bounds.Height));
        if (x != bounds.X || y != bounds.Y)
        {
            _menu.Location = new Point(x, y);
        }
    }

    private void OnHotkeyPressed(object? sender, int id)
    {
        if (id == PlainTextHotkeyId)
        {
            if (MakePlainText() && _settings.PasteAfterPlainText)
            {
                _ = KeyboardTyper.PasteAsync();
            }
        }
        else if (id == TypeHotkeyId)
        {
            TypeClipboard();
        }
    }

    /// <summary>
    /// Reads what is on the clipboard into the history. What was already there when the app
    /// started is not logged: it was copied before the app was watching.
    /// </summary>
    private void Capture(bool log)
    {
        if (_paused)
        {
            return;
        }

        string? source = SourceProgram(out bool fromThisApp);
        // The user can list programs whose request to be left out is not honoured.
        bool keepAnyway = CopyLog.IsListed(_settings.AlwaysKeepPrograms, source);
        switch (NativeClipboard.Read(_watcher.Handle, out ClipEntry? entry, ignoreExclusion: keepAnyway))
        {
            case ClipboardRead.Entry:
                _history.Add(entry!);
                if (log)
                {
                    LogCopy(entry!, source, fromThisApp);
                }

                break;
            case ClipboardRead.Excluded:
                EventLog.Write(
                    source is null
                        ? "A copy was left out of the history because the program that made it asked for that." + UnnamedCopyDetail()
                        : $"A copy from {source} was left out of the history because the program asked for that.",
                    EventLog.Information,
                    context: source ?? string.Empty);
                break;
            case ClipboardRead.Busy:
                EventLog.Write("The clipboard was in use by another program and could not be read.", EventLog.Warning);
                break;
        }
    }

    /// <summary>
    /// Writes the copy to the log, if the user has switched that on. What this app put on the
    /// clipboard itself is left out, as is anything from a program on the user's never-log list.
    /// </summary>
    private void LogCopy(ClipEntry entry, string? source, bool fromThisApp)
    {
        if (!_settings.LogCopiedText || fromThisApp || CopyLog.IsListed(_settings.NeverLogPrograms, source))
        {
            return;
        }

        string content = entry.IsImage ? entry.Label : CopyLog.Prepare(entry.Text!);
        EventLog.Write(content, EventLog.Information, EventLog.CopyComponent, source ?? string.Empty);
    }

    /// <summary>The name of the program that put the current content on the clipboard, when Windows knows it.</summary>
    private static string? SourceProgram(out bool fromThisApp)
    {
        fromThisApp = false;
        nint owner = NativeMethods.GetClipboardOwner();
        string? name = ProgramOfWindow(owner, out uint processId);
        fromThisApp = name is not null && processId == Environment.ProcessId;
        return name;
    }

    /// <summary>
    /// What can be said about a copy that Windows names no program for: the program whose window
    /// was in front, which is likely but not certain to be the one, and the kinds of content.
    /// </summary>
    private static string UnnamedCopyDetail()
    {
        string? front = ProgramOfWindow(NativeMethods.GetForegroundWindow(), out _);
        string formats = NativeClipboard.DescribeFormats();
        return " Windows did not say which program it was"
            + (front is null ? "." : $"; {front} was in front.")
            + (formats.Length == 0 ? string.Empty : $" It held: {formats}.");
    }

    private static string? ProgramOfWindow(nint window, out uint processId)
    {
        processId = 0;
        if (window == 0 || NativeMethods.GetWindowThreadProcessId(window, out processId) == 0)
        {
            return null;
        }

        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private void BuildMenu()
    {
        // Disposing an item also removes it from the menu, so take them from the end.
        for (int i = _menu.Items.Count - 1; i >= 0; i--)
        {
            _menu.Items[i].Dispose();
        }

        IReadOnlyList<ClipEntry> entries = _history.Entries;
        if (entries.Count == 0)
        {
            _menu.Items.Add(new ToolStripMenuItem("Nothing copied yet") { Enabled = false });
        }

        for (int i = 0; i < entries.Count; i++)
        {
            ClipEntry entry = entries[i];
            string label = $"{i + 1})  {entry.Label.Replace("&", "&&", StringComparison.Ordinal)}";
            _menu.Items.Add(new ToolStripMenuItem(label, null, (_, _) => Restore(entry)) { Checked = i == 0 && IsOnClipboard(entry) });
        }

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Item("Make plain text", () => MakePlainText(), _settings.PlainTextHotkey));

        var changeCase = new ToolStripMenuItem("Change case");
        changeCase.DropDownItems.Add(Item("lower case", () => Change(TextActions.ToLower)));
        changeCase.DropDownItems.Add(Item("UPPER CASE", () => Change(TextActions.ToUpper)));
        changeCase.DropDownItems.Add(Item("Proper Case", () => Change(TextActions.ToProper)));
        _menu.Items.Add(changeCase);

        var cleanUp = new ToolStripMenuItem("Clean up");
        cleanUp.DropDownItems.Add(Item("SharePoint or Teams link", CleanSharePointLink));
        cleanUp.DropDownItems.Add(Item("Safe Links address", UnwrapSafeLink));
        cleanUp.DropDownItems.Add(Item("Dashes to hyphens", () => Change(TextActions.DashesToHyphens)));
        cleanUp.DropDownItems.Add(Item("Trim spaces", () => Change(TextActions.TrimSpaces)));
        _menu.Items.Add(cleanUp);

        var snippets = new ToolStripMenuItem("Snippets");
        foreach (string snippet in _settings.Snippets)
        {
            string label = ClipEntry.FromText(snippet).Label.Replace("&", "&&", StringComparison.Ordinal);
            snippets.DropDownItems.Add(Item(label, () => PutSnippet(snippet)));
        }

        if (snippets.DropDownItems.Count == 0)
        {
            snippets.DropDownItems.Add(new ToolStripMenuItem("Add your own in Settings") { Enabled = false });
        }

        _menu.Items.Add(snippets);

        _menu.Items.Add(Item($"Type the clipboard in {TypeDelaySeconds} seconds", StartTypeDelay, _settings.TypeHotkey));

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Clear history", null, (_, _) => _history.Clear()) { Enabled = entries.Count > 0 });
        string pause = _settings.LogCopiedText ? "Pause history and logging" : "Pause history";
        _menu.Items.Add(new ToolStripMenuItem(pause, null, (_, _) => TogglePause()) { Checked = _paused });
        _menu.Items.Add(Item("Open log folder", OpenLogFolder));
        _menu.Items.Add(Item("Settings...", ShowSettings));
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Item("Exit", ExitThread));
    }

    private static ToolStripMenuItem Item(string text, Action action, string? shortcut = null)
    {
        return new ToolStripMenuItem(text, null, (_, _) => action())
        {
            ShortcutKeyDisplayString = string.IsNullOrEmpty(shortcut) ? null : shortcut,
        };
    }

    private bool IsOnClipboard(ClipEntry entry)
    {
        return !entry.IsImage && string.Equals(NativeClipboard.ReadCurrentText(_watcher.Handle), entry.Text, StringComparison.Ordinal);
    }

    private void Restore(ClipEntry entry)
    {
        bool done = entry.IsImage
            ? NativeClipboard.SetImage(_watcher.Handle, entry.Image.Span)
            : NativeClipboard.SetText(_watcher.Handle, entry.Text!);
        if (!done)
        {
            Tell("The clipboard is in use by another program. Try again in a moment.");
        }
    }

    private void PutSnippet(string snippet)
    {
        if (!NativeClipboard.SetText(_watcher.Handle, snippet))
        {
            Tell("The clipboard is in use by another program. Try again in a moment.");
        }
    }

    /// <summary>Puts the clipboard's text back as plain text only, which drops fonts, colours and links.</summary>
    private bool MakePlainText()
    {
        string? text = NativeClipboard.ReadCurrentText(_watcher.Handle);
        if (string.IsNullOrEmpty(text))
        {
            Tell("There is no text on the clipboard.");
            return false;
        }

        return NativeClipboard.SetText(_watcher.Handle, text);
    }

    private void Change(Func<string, string> change)
    {
        string? text = NativeClipboard.ReadCurrentText(_watcher.Handle);
        if (string.IsNullOrEmpty(text))
        {
            Tell("There is no text on the clipboard.");
            return;
        }

        NativeClipboard.SetText(_watcher.Handle, change(text));
    }

    private void CleanSharePointLink()
    {
        string text = NativeClipboard.ReadCurrentText(_watcher.Handle) ?? string.Empty;
        if (TextActions.TryCleanSharePointLink(text, out string cleaned))
        {
            NativeClipboard.SetText(_watcher.Handle, cleaned);
        }
        else
        {
            Tell("The clipboard does not hold a SharePoint link.");
        }
    }

    private void UnwrapSafeLink()
    {
        string text = NativeClipboard.ReadCurrentText(_watcher.Handle) ?? string.Empty;
        if (TextActions.TryUnwrapSafeLink(text, out string unwrapped))
        {
            NativeClipboard.SetText(_watcher.Handle, unwrapped);
        }
        else
        {
            Tell("The clipboard does not hold a Safe Links address.");
        }
    }

    /// <summary>From the menu, typing waits a few seconds so the window to type into can be clicked first.</summary>
    private void StartTypeDelay()
    {
        if (string.IsNullOrEmpty(NativeClipboard.ReadCurrentText(_watcher.Handle)))
        {
            Tell("There is no text on the clipboard.");
            return;
        }

        Tell($"Click where the text should go. Typing starts in {TypeDelaySeconds} seconds. Press Esc to stop it.");
        _typeDelay.Stop();
        _typeDelay.Start();
    }

    private async void TypeClipboard()
    {
        string? text = NativeClipboard.ReadCurrentText(_watcher.Handle);
        if (_typing || string.IsNullOrEmpty(text))
        {
            return;
        }

        _typing = true;
        try
        {
            bool finished = await KeyboardTyper.TypeAsync(text);
            EventLog.Write(finished ? $"Typed {text.Length} characters." : "Typing was stopped with Esc.");
        }
        finally
        {
            _typing = false;
        }
    }

    private static void OpenLogFolder()
    {
        Directory.CreateDirectory(EventLog.Folder);
        using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(EventLog.Folder) { UseShellExecute = true });
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _icon.Text = _paused ? "Blackglass Clip (paused)" : "Blackglass Clip";
        EventLog.Write(_paused ? "Paused." : "Resumed.");
    }

    private void ShowSettings()
    {
        if (_settingsForm is not null)
        {
            _settingsForm.Activate();
            return;
        }

        // The hotkeys are let go while the window is open, so that pressing one there sets it
        // instead of firing it.
        _watcher.SetHotkey(PlainTextHotkeyId, null);
        _watcher.SetHotkey(TypeHotkeyId, null);

        _settingsForm = new SettingsForm(_settings);
        _settingsForm.FormClosed += (_, _) =>
        {
            if (_settingsForm.DialogResult == DialogResult.OK)
            {
                _settings.Save();
                _history.Capacity = _settings.HistorySize;
                EventLog.DeleteFilesOlderThan(_settings.LogDaysKept);
                EventLog.Write(_settings.LogCopiedText ? "Settings saved. Copied text is being logged." : "Settings saved. Copied text is not being logged.");
            }

            _settingsForm.Dispose();
            _settingsForm = null;
            ApplyHotkeys(announceFailures: true);
        };
        _settingsForm.Show();
        _settingsForm.Activate();
    }

    private void ApplyHotkeys(bool announceFailures)
    {
        var failed = new List<string>();
        if (!_watcher.SetHotkey(PlainTextHotkeyId, Hotkey.Parse(_settings.PlainTextHotkey)))
        {
            failed.Add(_settings.PlainTextHotkey);
        }

        if (!_watcher.SetHotkey(TypeHotkeyId, Hotkey.Parse(_settings.TypeHotkey)))
        {
            failed.Add(_settings.TypeHotkey);
        }

        if (failed.Count > 0)
        {
            string keys = string.Join(" and ", failed);
            EventLog.Write($"Could not register {keys}: already in use.", EventLog.Warning);
            if (announceFailures)
            {
                Tell($"{keys} is already used by another program. Choose a different hotkey in Settings.");
            }
        }
    }

    private void Tell(string message)
    {
        _icon.ShowBalloonTip(4000, "Blackglass Clip", message, ToolTipIcon.None);
    }
}
