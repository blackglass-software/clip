using Blackglass.Clip.Core;

namespace Blackglass.Clip.Core.Tests;

public class ClipHistoryTests
{
    [Fact]
    public void Newest_entry_is_first()
    {
        var history = new ClipHistory();
        history.Add(ClipEntry.FromText("one"));
        history.Add(ClipEntry.FromText("two"));

        Assert.Equal(["two", "one"], history.Entries.Select(e => e.Text));
        Assert.Equal("two", history.Newest?.Text);
    }

    [Fact]
    public void Copying_an_existing_entry_moves_it_to_the_top()
    {
        var history = new ClipHistory();
        history.Add(ClipEntry.FromText("one"));
        history.Add(ClipEntry.FromText("two"));
        history.Add(ClipEntry.FromText("one"));

        Assert.Equal(["one", "two"], history.Entries.Select(e => e.Text));
    }

    [Fact]
    public void Oldest_entries_are_dropped_beyond_the_capacity()
    {
        var history = new ClipHistory(3);
        foreach (string text in new[] { "1", "2", "3", "4" })
        {
            history.Add(ClipEntry.FromText(text));
        }

        Assert.Equal(["4", "3", "2"], history.Entries.Select(e => e.Text));

        history.Capacity = 1;
        Assert.Equal(["4"], history.Entries.Select(e => e.Text));
    }

    [Fact]
    public void Identical_images_are_one_entry_and_differ_from_text()
    {
        var history = new ClipHistory();
        history.Add(ClipEntry.FromImage([1, 2, 3]));
        history.Add(ClipEntry.FromText("text"));
        history.Add(ClipEntry.FromImage([1, 2, 3]));
        history.Add(ClipEntry.FromImage([1, 2, 4]));

        Assert.Equal(3, history.Entries.Count);
        Assert.True(history.Entries[0].IsImage);
        Assert.True(history.Entries[1].IsImage);
        Assert.Equal("text", history.Entries[2].Text);
    }

    [Fact]
    public void Text_label_is_one_short_line()
    {
        Assert.Equal("first second", ClipEntry.FromText("  first\r\n\tsecond ").Label);
        Assert.Equal("(white space)", ClipEntry.FromText(" \r\n").Label);

        string label = ClipEntry.FromText(new string('a', 80)).Label;
        Assert.Equal(50, label.Length);
        Assert.EndsWith("...", label, StringComparison.Ordinal);
    }

    [Fact]
    public void Image_label_gives_its_dimensions()
    {
        byte[] bitmap = new byte[2048];
        BitConverter.TryWriteBytes(bitmap.AsSpan(0), 40);
        BitConverter.TryWriteBytes(bitmap.AsSpan(4), 640);
        BitConverter.TryWriteBytes(bitmap.AsSpan(8), -480);

        Assert.Equal("Image 640 x 480 (2 KB)", ClipEntry.FromImage(bitmap).Label);
    }
}
