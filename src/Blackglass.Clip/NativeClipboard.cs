using System.Runtime.InteropServices;
using Blackglass.Clip.Core;

namespace Blackglass.Clip;

/// <summary>What was found when the clipboard was read.</summary>
internal enum ClipboardRead
{
    /// <summary>Text or a picture was read.</summary>
    Entry,

    /// <summary>The clipboard holds something else, such as copied files, or nothing.</summary>
    Nothing,

    /// <summary>The copying program asked for the content to be kept out of clipboard histories.</summary>
    Excluded,

    /// <summary>Another program kept the clipboard locked.</summary>
    Busy,
}

/// <summary>
/// Reads and writes the clipboard through Windows directly, so that a picture goes back as exactly
/// the bytes that came out, and so that the markers password managers leave can be seen.
/// </summary>
internal static unsafe class NativeClipboard
{
    /// <summary>Pictures larger than this are not kept: a few would use a great deal of memory.</summary>
    private const long MaxImageBytes = 128L * 1024 * 1024;

    // Password managers add these formats to what they copy. The first means "do not record this
    // at all"; the second carries a number that is zero when the copy must stay out of histories.
    private static readonly uint ExcludeFromMonitors = NativeMethods.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint CanIncludeInHistory = NativeMethods.RegisterClipboardFormat("CanIncludeInClipboardHistory");

    public static ClipboardRead Read(nint owner, out ClipEntry? entry, bool ignoreExclusion = false)
    {
        entry = null;
        if (!Open(owner))
        {
            return ClipboardRead.Busy;
        }

        try
        {
            if (!ignoreExclusion && IsExcluded())
            {
                return ClipboardRead.Excluded;
            }

            // Text wins over a picture: rich text from some programs also offers a bitmap of
            // itself, and the text is what was meant.
            if (NativeMethods.IsClipboardFormatAvailable(NativeMethods.CfUnicodeText))
            {
                string? text = ReadText();
                if (!string.IsNullOrEmpty(text))
                {
                    entry = ClipEntry.FromText(text);
                    return ClipboardRead.Entry;
                }
            }
            else if (NativeMethods.IsClipboardFormatAvailable(NativeMethods.CfDib))
            {
                byte[]? image = ReadBytes(NativeMethods.CfDib, MaxImageBytes);
                if (image is { Length: > 0 })
                {
                    entry = ClipEntry.FromImage(image);
                    return ClipboardRead.Entry;
                }
            }

            return ClipboardRead.Nothing;
        }
        finally
        {
            NativeMethods.CloseClipboard();
        }
    }

    /// <summary>The text on the clipboard now, or null when there is none or it could not be read.</summary>
    public static string? ReadCurrentText(nint owner)
    {
        if (!Open(owner))
        {
            return null;
        }

        try
        {
            return NativeMethods.IsClipboardFormatAvailable(NativeMethods.CfUnicodeText) ? ReadText() : null;
        }
        finally
        {
            NativeMethods.CloseClipboard();
        }
    }

    /// <summary>Replaces the clipboard with plain text only, which drops any formatting.</summary>
    public static bool SetText(nint owner, string text)
    {
        ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes((text + '\0').AsSpan());
        return Set(owner, NativeMethods.CfUnicodeText, bytes);
    }

    public static bool SetImage(nint owner, ReadOnlySpan<byte> deviceIndependentBitmap)
    {
        return Set(owner, NativeMethods.CfDib, deviceIndependentBitmap);
    }

    private static bool Set(nint owner, uint format, ReadOnlySpan<byte> bytes)
    {
        nint memory = NativeMethods.GlobalAlloc(NativeMethods.GmemMoveable, (nuint)bytes.Length);
        if (memory == 0)
        {
            return false;
        }

        nint target = NativeMethods.GlobalLock(memory);
        if (target == 0)
        {
            NativeMethods.GlobalFree(memory);
            return false;
        }

        bytes.CopyTo(new Span<byte>((void*)target, bytes.Length));
        NativeMethods.GlobalUnlock(memory);

        if (!Open(owner))
        {
            NativeMethods.GlobalFree(memory);
            return false;
        }

        try
        {
            // Once the clipboard accepts the memory it owns it, so it is only freed on failure.
            if (NativeMethods.EmptyClipboard() && NativeMethods.SetClipboardData(format, memory) != 0)
            {
                return true;
            }

            NativeMethods.GlobalFree(memory);
            return false;
        }
        finally
        {
            NativeMethods.CloseClipboard();
        }
    }

    /// <summary>Another program may hold the clipboard for a moment, so opening is tried a few times.</summary>
    private static bool Open(nint owner)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            if (NativeMethods.OpenClipboard(owner))
            {
                return true;
            }

            Thread.Sleep(15);
        }

        return false;
    }

    /// <summary>
    /// The names of the kinds of content on the clipboard, for the log. The standard kinds, which
    /// have no name of their own in Windows, are given by number.
    /// </summary>
    public static string DescribeFormats()
    {
        const int MaxFormats = 64;
        uint* formats = stackalloc uint[MaxFormats];
        if (!NativeMethods.GetUpdatedClipboardFormats(formats, MaxFormats, out uint count) || count == 0)
        {
            return string.Empty;
        }

        const int MaxName = 128;
        char* name = stackalloc char[MaxName];
        var names = new List<string>((int)count);
        for (int i = 0; i < count; i++)
        {
            int length = NativeMethods.GetClipboardFormatName(formats[i], name, MaxName);
            names.Add(length > 0 ? new string(name, 0, length) : StandardFormatName(formats[i]));
        }

        return string.Join(", ", names);
    }

    private static string StandardFormatName(uint format) => format switch
    {
        1 => "text",
        2 => "bitmap",
        3 => "metafile picture",
        7 => "OEM text",
        8 => "device-independent bitmap",
        13 => "Unicode text",
        14 => "enhanced metafile",
        15 => "files",
        16 => "locale",
        17 => "bitmap version 5",
        _ => $"format {format}",
    };

    private static bool IsExcluded()
    {
        if (NativeMethods.IsClipboardFormatAvailable(ExcludeFromMonitors))
        {
            return true;
        }

        if (NativeMethods.IsClipboardFormatAvailable(CanIncludeInHistory))
        {
            byte[]? value = ReadBytes(CanIncludeInHistory, 16);
            return value is { Length: >= 4 } && BitConverter.ToInt32(value, 0) == 0;
        }

        return false;
    }

    private static string? ReadText()
    {
        byte[]? bytes = ReadBytes(NativeMethods.CfUnicodeText, int.MaxValue - 64);
        if (bytes is null)
        {
            return null;
        }

        ReadOnlySpan<char> characters = MemoryMarshal.Cast<byte, char>(bytes);
        int end = characters.IndexOf('\0');
        return new string(end < 0 ? characters : characters[..end]);
    }

    private static byte[]? ReadBytes(uint format, long maxBytes)
    {
        nint memory = NativeMethods.GetClipboardData(format);
        if (memory == 0)
        {
            return null;
        }

        nuint size = NativeMethods.GlobalSize(memory);
        if (size == 0 || size > (nuint)maxBytes)
        {
            return null;
        }

        nint source = NativeMethods.GlobalLock(memory);
        if (source == 0)
        {
            return null;
        }

        try
        {
            return new ReadOnlySpan<byte>((void*)source, (int)size).ToArray();
        }
        finally
        {
            NativeMethods.GlobalUnlock(memory);
        }
    }
}
