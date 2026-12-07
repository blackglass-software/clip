using Blackglass.Clip.Core;

namespace Blackglass.Clip.Core.Tests;

public class CopyLogTests
{
    [Fact]
    public void Ordinary_text_is_logged_as_it_is()
    {
        Assert.Equal("two\r\nlines", CopyLog.Prepare("two\r\nlines"));
    }

    [Fact]
    public void Text_cannot_end_its_own_log_entry()
    {
        Assert.DoesNotContain("]LOG]!>", CopyLog.Prepare("before ]LOG]!><time=\"x\"> after"), StringComparison.Ordinal);
    }

    [Fact]
    public void Very_long_text_is_cut_short_with_a_note()
    {
        string prepared = CopyLog.Prepare(new string('a', CopyLog.MaxLoggedLength + 25));

        Assert.StartsWith(new string('a', CopyLog.MaxLoggedLength) + "...", prepared, StringComparison.Ordinal);
        Assert.EndsWith("(25 more characters not logged)", prepared, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("KeePass", true)]
    [InlineData("keepass.EXE", true)]
    [InlineData(" Notepad ", true)]
    [InlineData("KeePassXC", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Listed_programs_are_matched_by_name(string? program, bool expected)
    {
        Assert.Equal(expected, CopyLog.IsListed(["KeePass.exe", "notepad", " "], program));
    }

    [Fact]
    public void A_typed_list_is_tidied()
    {
        Assert.Equal(["KeePass", "notepad"], CopyLog.CleanList([" KeePass.exe ", "", "notepad", "KEEPASS"]));
    }
}
