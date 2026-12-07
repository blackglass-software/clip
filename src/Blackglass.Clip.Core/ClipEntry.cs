using System.Buffers.Binary;
using System.Globalization;

namespace Blackglass.Clip.Core;

/// <summary>
/// One thing that was copied: either text, or a picture held as the bytes of a device-independent
/// bitmap exactly as the clipboard gave them, so it can be put back unchanged.
/// </summary>
public sealed class ClipEntry : IEquatable<ClipEntry>
{
    private const int MaxLabelLength = 50;

    private readonly byte[]? _image;

    private ClipEntry(string? text, byte[]? image)
    {
        Text = text;
        _image = image;
    }

    /// <summary>The copied text, or null when the entry is a picture.</summary>
    public string? Text { get; }

    public bool IsImage => _image is not null;

    /// <summary>The bitmap bytes, or empty when the entry is text.</summary>
    public ReadOnlyMemory<byte> Image => _image;

    public static ClipEntry FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new ClipEntry(text, null);
    }

    public static ClipEntry FromImage(byte[] deviceIndependentBitmap)
    {
        ArgumentNullException.ThrowIfNull(deviceIndependentBitmap);
        return new ClipEntry(null, deviceIndependentBitmap);
    }

    /// <summary>
    /// A single short line to show in a menu: white space runs become one space, and long text is
    /// cut to fit. A picture is described by its size.
    /// </summary>
    public string Label
    {
        get
        {
            if (_image is not null)
            {
                return DescribeImage(_image);
            }

            string line = string.Join(' ', Text!.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (line.Length == 0)
            {
                return "(white space)";
            }

            return line.Length > MaxLabelLength ? string.Concat(line.AsSpan(0, MaxLabelLength - 3), "...") : line;
        }
    }

    public bool Equals(ClipEntry? other)
    {
        if (other is null)
        {
            return false;
        }

        if (_image is not null)
        {
            return other._image is not null && _image.AsSpan().SequenceEqual(other._image);
        }

        return other._image is null && string.Equals(Text, other.Text, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => Equals(obj as ClipEntry);

    public override int GetHashCode()
    {
        if (_image is null)
        {
            return string.GetHashCode(Text, StringComparison.Ordinal);
        }

        var hash = new HashCode();
        hash.Add(_image.Length);
        hash.AddBytes(_image.AsSpan(0, Math.Min(_image.Length, 256)));
        return hash.ToHashCode();
    }

    private static string DescribeImage(byte[] image)
    {
        string size = FormatSize(image.Length);

        // A bitmap starts with a header whose width and height are at bytes 4 and 8. The height
        // is negative when the rows are stored top to bottom.
        if (image.Length < 12)
        {
            return string.Create(CultureInfo.CurrentCulture, $"Image ({size})");
        }

        int width = BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(4));
        long height = Math.Abs((long)BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(8)));
        return string.Create(CultureInfo.CurrentCulture, $"Image {width} x {height} ({size})");
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => string.Create(CultureInfo.CurrentCulture, $"{bytes} bytes"),
        < 1024 * 1024 => string.Create(CultureInfo.CurrentCulture, $"{bytes / 1024.0:0} KB"),
        _ => string.Create(CultureInfo.CurrentCulture, $"{bytes / (1024.0 * 1024.0):0.0} MB"),
    };
}
