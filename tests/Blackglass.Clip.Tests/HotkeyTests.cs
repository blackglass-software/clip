using System.Windows.Forms;

namespace Blackglass.Clip.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+V", Keys.V, true, true, false)]
    [InlineData("ctrl + shift + d", Keys.D, true, false, true)]
    [InlineData("Alt+1", Keys.D1, false, true, false)]
    [InlineData("F9", Keys.F9, false, false, false)]
    [InlineData("Ctrl+Oemtilde", Keys.Oemtilde, true, false, false)]
    public void Hotkeys_are_read_from_text(string text, Keys key, bool control, bool alt, bool shift)
    {
        Assert.Equal(new Hotkey(key, control, alt, shift), Hotkey.Parse(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("V")]
    [InlineData("Shift+V")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Nonsense")]
    [InlineData("Ctrl+A+B")]
    [InlineData("Ctrl+65")]
    public void Unusable_hotkeys_are_refused(string? text)
    {
        Assert.Null(Hotkey.Parse(text));
    }

    [Theory]
    [InlineData("Ctrl+Alt+V")]
    [InlineData("Ctrl+Shift+D")]
    [InlineData("Alt+1")]
    [InlineData("F9")]
    public void Hotkeys_are_written_as_they_are_read(string text)
    {
        Assert.Equal(text, Hotkey.Parse(text).ToString());
    }

    [Fact]
    public void A_pressed_key_combination_becomes_a_hotkey()
    {
        Assert.Equal(new Hotkey(Keys.V, true, true, false), Hotkey.FromKeyData(Keys.Control | Keys.Alt | Keys.V));
        Assert.Null(Hotkey.FromKeyData(Keys.Control | Keys.ControlKey));
        Assert.Null(Hotkey.FromKeyData(Keys.Shift | Keys.A));
    }
}
