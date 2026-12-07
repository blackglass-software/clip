namespace Blackglass.Clip;

/// <summary>
/// A hidden window that Windows tells when the clipboard changes and when a hotkey is pressed.
/// Nothing is polled: the app does no work until one of those happens.
/// </summary>
internal sealed class ClipboardWatcher : NativeWindow, IDisposable
{
    private readonly HashSet<int> _hotkeys = [];

    public ClipboardWatcher()
    {
        CreateHandle(new CreateParams { Parent = NativeMethods.HwndMessage });
        NativeMethods.AddClipboardFormatListener(Handle);
    }

    public event EventHandler? ClipboardChanged;

    /// <summary>Raised with the id the hotkey was registered under.</summary>
    public event EventHandler<int>? HotkeyPressed;

    /// <summary>
    /// Registers <paramref name="hotkey"/> under <paramref name="id"/>, replacing whatever that id
    /// had before. Null just removes it. Returns false when another program already has the key.
    /// </summary>
    public bool SetHotkey(int id, Hotkey? hotkey)
    {
        if (_hotkeys.Remove(id))
        {
            NativeMethods.UnregisterHotKey(Handle, id);
        }

        if (hotkey is not { } wanted)
        {
            return true;
        }

        uint modifiers = NativeMethods.ModNoRepeat
            | (wanted.Control ? NativeMethods.ModControl : 0)
            | (wanted.Alt ? NativeMethods.ModAlt : 0)
            | (wanted.Shift ? NativeMethods.ModShift : 0);
        if (!NativeMethods.RegisterHotKey(Handle, id, modifiers, (uint)wanted.Key))
        {
            return false;
        }

        _hotkeys.Add(id);
        return true;
    }

    public void Dispose()
    {
        if (Handle == 0)
        {
            return;
        }

        foreach (int id in _hotkeys)
        {
            NativeMethods.UnregisterHotKey(Handle, id);
        }

        _hotkeys.Clear();
        NativeMethods.RemoveClipboardFormatListener(Handle);
        DestroyHandle();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WmClipboardUpdate)
        {
            ClipboardChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (m.Msg == NativeMethods.WmHotkey)
        {
            HotkeyPressed?.Invoke(this, (int)m.WParam);
        }

        base.WndProc(ref m);
    }
}
