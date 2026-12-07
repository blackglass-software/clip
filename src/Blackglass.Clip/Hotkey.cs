namespace Blackglass.Clip;

/// <summary>
/// A key with its modifiers, such as Ctrl+Alt+V. It is written to the settings file in the same
/// form it is shown in.
/// </summary>
internal readonly record struct Hotkey(Keys Key, bool Control, bool Alt, bool Shift)
{
    /// <summary>
    /// A hotkey is taken from every other program while it is registered, so a plain letter or
    /// Shift with a letter is refused: it would stop that letter being typed anywhere.
    /// </summary>
    public bool IsUsable => Key != Keys.None && !IsModifier(Key) && (Control || Alt || Key is >= Keys.F1 and <= Keys.F24);

    public static Hotkey? FromKeyData(Keys keyData)
    {
        var hotkey = new Hotkey(
            keyData & Keys.KeyCode,
            keyData.HasFlag(Keys.Control),
            keyData.HasFlag(Keys.Alt),
            keyData.HasFlag(Keys.Shift));
        return hotkey.IsUsable ? hotkey : null;
    }

    public static Hotkey? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        Keys key = Keys.None;
        bool control = false, alt = false, shift = false;
        foreach (string part in text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase))
            {
                control = true;
            }
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                alt = true;
            }
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                shift = true;
            }
            else if (part.Length == 1 && char.IsAsciiDigit(part[0]))
            {
                key = Keys.D0 + (part[0] - '0');
            }
            else if (key != Keys.None || char.IsAsciiDigit(part[0]) || !Enum.TryParse(part, ignoreCase: true, out key))
            {
                return null;
            }
        }

        var hotkey = new Hotkey(key & Keys.KeyCode, control, alt, shift);
        return hotkey.IsUsable ? hotkey : null;
    }

    public override string ToString()
    {
        string name = Key is >= Keys.D0 and <= Keys.D9 ? ((char)('0' + (Key - Keys.D0))).ToString() : Key.ToString();
        return (Control ? "Ctrl+" : string.Empty) + (Alt ? "Alt+" : string.Empty) + (Shift ? "Shift+" : string.Empty) + name;
    }

    private static bool IsModifier(Keys key)
    {
        return key is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
            or Keys.Menu or Keys.LMenu or Keys.RMenu
            or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey
            or Keys.LWin or Keys.RWin;
    }
}
