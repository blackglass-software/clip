using Blackglass.Clip.Core;

namespace Blackglass.Clip;

/// <summary>The settings window. Its choices are written into the settings object when OK is pressed.</summary>
internal sealed class SettingsForm : Form
{
    private readonly Settings _settings;
    private readonly NumericUpDown _historySize = new() { Minimum = ClipHistory.MinCapacity, Maximum = ClipHistory.MaxCapacity, Width = 70 };
    private readonly HotkeyBox _plainTextHotkey = new();
    private readonly HotkeyBox _typeHotkey = new();
    private readonly CheckBox _pasteAfter = new() { Text = "Paste straight after making plain text with the hotkey", AutoSize = true };
    private readonly CheckBox _startAtSignIn = new() { Text = "Start Blackglass Clip when I sign in", AutoSize = true };
    private readonly CheckBox _logCopiedText = new() { Text = "Also write the text I copy to the log", AutoSize = true };
    private readonly NumericUpDown _logDaysKept = new() { Minimum = CopyLog.MinDaysKept, Maximum = CopyLog.MaxDaysKept, Width = 70 };
    private readonly TextBox _neverLog = new() { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Width = 170, Height = 62 };
    private readonly TextBox _alwaysKeep = new() { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Width = 170, Height = 62 };
    private readonly TextBox _snippets = new() { Multiline = true, AcceptsReturn = true, WordWrap = false, ScrollBars = ScrollBars.Both, Width = 170, Height = 78 };

    public SettingsForm(Settings settings)
    {
        _settings = settings;

        Text = "Blackglass Clip settings";
        Font = SystemFonts.MessageBoxFont ?? Font;
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(14);
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);

        var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        AddRow(layout, "Copies kept in the history:", _historySize);
        AddRow(layout, "Hotkey to make plain text:", _plainTextHotkey);
        AddRow(layout, "Hotkey to type the clipboard:", _typeHotkey);

        var hint = new Label
        {
            Text = "Click a hotkey box and press the keys, with Ctrl or Alt. Backspace clears it.",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 2, 3, 10),
        };
        layout.Controls.Add(hint);
        layout.SetColumnSpan(hint, 2);

        _pasteAfter.Margin = new Padding(3, 3, 3, 6);
        layout.Controls.Add(_pasteAfter);
        layout.SetColumnSpan(_pasteAfter, 2);
        layout.Controls.Add(_startAtSignIn);
        layout.SetColumnSpan(_startAtSignIn, 2);
        AddRow(layout, "Always keep copies from these programs,\neven when they ask to be left out\n(one name on each line, such as msrdc):", _alwaysKeep);

        AddRow(layout, "Snippets: your own pieces of text, to put\non the clipboard from the menu (one on\neach line; kept as plain text, so not for\npasswords):", _snippets);

        var logHeading = new Label { Text = "Log", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 4) };
        layout.Controls.Add(logHeading);
        layout.SetColumnSpan(logHeading, 2);
        var logNote = new Label
        {
            Text = "The log always records what the app does. Copies that programs mark as\nprivate are never logged, unless the program is in the list above, and\nnothing is logged while paused.",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 0, 3, 6),
        };
        layout.Controls.Add(logNote);
        layout.SetColumnSpan(logNote, 2);
        layout.Controls.Add(_logCopiedText);
        layout.SetColumnSpan(_logCopiedText, 2);
        AddRow(layout, "Delete log files after this many days:", _logDaysKept);
        AddRow(layout, "Never log copies from these programs\n(one name on each line, such as KeePass):", _neverLog);

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(86, 0) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(86, 0) };
        ok.Click += (_, _) => { Apply(); Close(); };
        cancel.Click += (_, _) => Close();

        var version = new Label { Text = $"Version {TrayApp.AppVersion}", AutoSize = true, ForeColor = SystemColors.GrayText, Anchor = AnchorStyles.Left };
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Anchor = AnchorStyles.Right, Margin = new Padding(0, 14, 0, 0) };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        version.Margin = new Padding(3, 20, 3, 0);
        layout.Controls.Add(version);
        layout.Controls.Add(buttons);

        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;

        _historySize.Value = settings.HistorySize;
        _plainTextHotkey.Hotkey = Hotkey.Parse(settings.PlainTextHotkey);
        _typeHotkey.Hotkey = Hotkey.Parse(settings.TypeHotkey);
        _pasteAfter.Checked = settings.PasteAfterPlainText;
        _startAtSignIn.Checked = StartupRegistration.IsEnabled;
        _logCopiedText.Checked = settings.LogCopiedText;
        _logDaysKept.Value = settings.LogDaysKept;
        _neverLog.Lines = [.. settings.NeverLogPrograms];
        _alwaysKeep.Lines = [.. settings.AlwaysKeepPrograms];
        _snippets.Lines = [.. settings.Snippets];
        _logCopiedText.Click += (_, _) => ConfirmLogging();
    }

    /// <summary>Switching on the logging of copied text is only done after a plain warning.</summary>
    private void ConfirmLogging()
    {
        if (!_logCopiedText.Checked)
        {
            return;
        }

        DialogResult answer = MessageBox.Show(
            this,
            "Everything you copy as text will be written to a log file on this PC, in plain text that anyone who can open your files can read."
            + Environment.NewLine + Environment.NewLine
            + "Copies that password managers mark as private are never logged. A password copied from a program that does not mark it will be logged."
            + Environment.NewLine + Environment.NewLine
            + "Switch this on?",
            "Log copied text",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        _logCopiedText.Checked = answer == DialogResult.Yes;
    }

    private static void AddRow(TableLayoutPanel layout, string label, Control control)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 6) });
        control.Anchor = AnchorStyles.Left;
        layout.Controls.Add(control);
    }

    private void Apply()
    {
        _settings.HistorySize = (int)_historySize.Value;
        _settings.PlainTextHotkey = _plainTextHotkey.Hotkey?.ToString() ?? string.Empty;
        _settings.TypeHotkey = _typeHotkey.Hotkey?.ToString() ?? string.Empty;
        _settings.PasteAfterPlainText = _pasteAfter.Checked;
        _settings.LogCopiedText = _logCopiedText.Checked;
        _settings.LogDaysKept = (int)_logDaysKept.Value;
        _settings.NeverLogPrograms = CopyLog.CleanList(_neverLog.Lines);
        _settings.AlwaysKeepPrograms = CopyLog.CleanList(_alwaysKeep.Lines);
        _settings.Snippets = Snippets.Clean(_snippets.Lines);
        if (_settings.TypeHotkey.Length > 0 && _settings.TypeHotkey == _settings.PlainTextHotkey)
        {
            _settings.TypeHotkey = string.Empty;
        }

        StartupRegistration.Set(_startAtSignIn.Checked);
        DialogResult = DialogResult.OK;
    }

    /// <summary>A box that shows a hotkey and takes a new one from the next keys pressed in it.</summary>
    private sealed class HotkeyBox : TextBox
    {
        private Hotkey? _hotkey;

        public HotkeyBox()
        {
            ReadOnly = true;
            Width = 170;
            ShortcutsEnabled = false;
            Show(null);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Hotkey? Hotkey
        {
            get => _hotkey;
            set => Show(value);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (keyData is Keys.Tab or (Keys.Tab | Keys.Shift) or Keys.Enter or Keys.Escape)
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (keyData is Keys.Back or Keys.Delete)
            {
                Show(null);
            }
            else if (Clip.Hotkey.FromKeyData(keyData) is { } pressed)
            {
                Show(pressed);
            }
            else if (key is not (Keys.ControlKey or Keys.Menu or Keys.ShiftKey))
            {
                System.Media.SystemSounds.Beep.Play();
            }

            return true;
        }

        private void Show(Hotkey? hotkey)
        {
            _hotkey = hotkey;
            Text = hotkey?.ToString() ?? "None";
        }
    }
}
