using System.Runtime.InteropServices;

namespace Blackglass.Clip;

/// <summary>
/// Types text as key presses, for consoles and remote sessions that refuse a paste. Pressing Esc
/// stops it.
/// </summary>
internal static unsafe class KeyboardTyper
{
    private const int DelayBetweenKeysMs = 8;

    /// <summary>Types <paramref name="text"/> into whichever window has the keyboard. Returns false if stopped with Esc.</summary>
    public static Task<bool> TypeAsync(string text)
    {
        return Task.Run(() =>
        {
            WaitForModifiersToBeReleased();
            bool capsLock = (NativeMethods.GetKeyState(NativeMethods.VkCapital) & 1) != 0;
            foreach (char c in text)
            {
                if ((NativeMethods.GetAsyncKeyState(NativeMethods.VkEscape) & 0x8000) != 0)
                {
                    return false;
                }

                if (c == '\r')
                {
                    continue;
                }

                TypeCharacter(c, capsLock);
                Thread.Sleep(DelayBetweenKeysMs);
            }

            return true;
        });
    }

    /// <summary>Presses Ctrl+V in whichever window has the keyboard.</summary>
    public static Task PasteAsync()
    {
        return Task.Run(() =>
        {
            WaitForModifiersToBeReleased();
            ushort v = (ushort)Keys.V;
            Send(
                Key(NativeMethods.VkControl, up: false),
                Key(v, up: false),
                Key(v, up: true),
                Key(NativeMethods.VkControl, up: true));
        });
    }

    /// <summary>
    /// A hotkey's own Ctrl, Alt or Shift is still held when it fires, and would combine with the
    /// keys typed here, so nothing is sent until they are let go (or a few seconds pass).
    /// </summary>
    private static void WaitForModifiersToBeReleased()
    {
        ReadOnlySpan<ushort> modifiers =
        [
            NativeMethods.VkShift, NativeMethods.VkControl, NativeMethods.VkMenu, NativeMethods.VkLWin, NativeMethods.VkRWin,
        ];
        for (int waited = 0; waited < 3000; waited += 20)
        {
            bool held = false;
            foreach (ushort key in modifiers)
            {
                held |= (NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0;
            }

            if (!held)
            {
                return;
            }

            Thread.Sleep(20);
        }
    }

    private static void TypeCharacter(char c, bool capsLock)
    {
        if (c == '\n')
        {
            Send(Key(NativeMethods.VkReturn, up: false), Key(NativeMethods.VkReturn, up: true));
            return;
        }

        // Where the keyboard layout has a key for the character, with or without Shift, that key
        // is pressed: virtual machine consoles only understand real keys. Anything else (and
        // letters while Caps Lock is on, which would come out in the wrong case) is sent as the
        // character itself.
        short scan = NativeMethods.VkKeyScan(c);
        int shiftState = (scan >> 8) & 0xFF;
        bool realKey = scan != -1 && shiftState is 0 or 1 && !(capsLock && char.IsLetter(c));
        if (!realKey)
        {
            Send(Character(c, up: false), Character(c, up: true));
            return;
        }

        ushort key = (ushort)(scan & 0xFF);
        if (shiftState == 1)
        {
            Send(Key(NativeMethods.VkShift, up: false), Key(key, up: false), Key(key, up: true), Key(NativeMethods.VkShift, up: true));
        }
        else
        {
            Send(Key(key, up: false), Key(key, up: true));
        }
    }

    private static NativeMethods.Input Key(ushort virtualKey, bool up)
    {
        var input = new NativeMethods.Input { Type = NativeMethods.InputKeyboard };
        input.Data.Keyboard.VirtualKey = virtualKey;
        input.Data.Keyboard.ScanCode = (ushort)NativeMethods.MapVirtualKey(virtualKey, 0);
        input.Data.Keyboard.Flags = up ? NativeMethods.KeyEventKeyUp : 0;
        return input;
    }

    private static NativeMethods.Input Character(char c, bool up)
    {
        var input = new NativeMethods.Input { Type = NativeMethods.InputKeyboard };
        input.Data.Keyboard.ScanCode = c;
        input.Data.Keyboard.Flags = NativeMethods.KeyEventUnicode | (up ? NativeMethods.KeyEventKeyUp : 0);
        return input;
    }

    private static void Send(params ReadOnlySpan<NativeMethods.Input> inputs)
    {
        fixed (NativeMethods.Input* first = inputs)
        {
            _ = NativeMethods.SendInput((uint)inputs.Length, first, Marshal.SizeOf<NativeMethods.Input>());
        }
    }
}
