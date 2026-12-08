using System.Windows.Forms;
using Blackglass.Clip.Core;

namespace Blackglass.Clip.Tests;

/// <summary>
/// These use the real clipboard of the session running the tests, and put back the text that
/// was on it.
/// </summary>
[Collection("Clipboard")]
public sealed class ClipboardTests : IDisposable
{
    private readonly ClipboardWatcher _window = new();
    private readonly string? _before;

    public ClipboardTests()
    {
        _before = NativeClipboard.ReadCurrentText(_window.Handle);
    }

    public void Dispose()
    {
        if (_before is not null)
        {
            NativeClipboard.SetText(_window.Handle, _before);
        }

        _window.Dispose();
    }

    [Fact]
    public void Text_goes_on_and_comes_back()
    {
        const string text = "Plain – text with \U0001F600 and\r\ntwo lines";
        Assert.True(NativeClipboard.SetText(_window.Handle, text));

        Assert.Equal(ClipboardRead.Entry, NativeClipboard.Read(_window.Handle, out ClipEntry? entry));
        Assert.Equal(text, entry!.Text);
        Assert.Equal(text, NativeClipboard.ReadCurrentText(_window.Handle));
    }

    [Fact]
    public void An_image_comes_back_byte_for_byte()
    {
        // A 2 by 2 bitmap, 32 bits a pixel: a 40 byte header and 16 bytes of pixels.
        byte[] bitmap = new byte[56];
        BitConverter.TryWriteBytes(bitmap.AsSpan(0), 40);
        BitConverter.TryWriteBytes(bitmap.AsSpan(4), 2);
        BitConverter.TryWriteBytes(bitmap.AsSpan(8), 2);
        BitConverter.TryWriteBytes(bitmap.AsSpan(12), (short)1);
        BitConverter.TryWriteBytes(bitmap.AsSpan(14), (short)32);
        BitConverter.TryWriteBytes(bitmap.AsSpan(20), 16);
        for (int i = 40; i < bitmap.Length; i++)
        {
            bitmap[i] = (byte)(i * 7);
        }

        Assert.True(NativeClipboard.SetImage(_window.Handle, bitmap));

        Assert.Equal(ClipboardRead.Entry, NativeClipboard.Read(_window.Handle, out ClipEntry? entry));
        Assert.True(entry!.IsImage);
        Assert.Equal(bitmap, entry.Image.ToArray());
    }

    [Fact]
    public void Making_plain_text_drops_every_other_format()
    {
        var data = new DataObject();
        data.SetData(DataFormats.Rtf, @"{\rtf1 {\b Bold}}");
        data.SetData(DataFormats.UnicodeText, "Bold");
        RunOnStaThread(() => Clipboard.SetDataObject(data, copy: true));

        string? text = NativeClipboard.ReadCurrentText(_window.Handle);
        Assert.Equal("Bold", text);
        Assert.True(NativeClipboard.SetText(_window.Handle, text!));

        bool hasRtf = true;
        RunOnStaThread(() => hasRtf = Clipboard.ContainsData(DataFormats.Rtf));
        Assert.False(hasRtf);
    }

    [Theory]
    [InlineData("ExcludeClipboardContentFromMonitorProcessing", 1)]
    [InlineData("CanIncludeInClipboardHistory", 0)]
    public void A_copy_marked_by_a_password_manager_is_left_out(string format, int value)
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, "secret");
        data.SetData(format, new MemoryStream(BitConverter.GetBytes(value)));
        RunOnStaThread(() => Clipboard.SetDataObject(data, copy: true));

        Assert.Equal(ClipboardRead.Excluded, NativeClipboard.Read(_window.Handle, out ClipEntry? entry));
        Assert.Null(entry);
    }

    [Fact]
    public void A_marked_copy_is_kept_when_the_mark_is_to_be_ignored()
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, "from a listed program");
        data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(BitConverter.GetBytes(1)));
        RunOnStaThread(() => Clipboard.SetDataObject(data, copy: true));

        Assert.Equal(ClipboardRead.Entry, NativeClipboard.Read(_window.Handle, out ClipEntry? entry, ignoreExclusion: true));
        Assert.Equal("from a listed program", entry!.Text);
    }

    [Fact]
    public void A_copy_marked_as_allowed_in_histories_is_kept()
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, "not secret");
        data.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(1)));
        RunOnStaThread(() => Clipboard.SetDataObject(data, copy: true));

        Assert.Equal(ClipboardRead.Entry, NativeClipboard.Read(_window.Handle, out ClipEntry? entry));
        Assert.Equal("not secret", entry!.Text);
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                failure = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw new InvalidOperationException("The clipboard could not be used.", failure);
        }
    }
}
