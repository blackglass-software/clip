using Blackglass.Clip.Core;

namespace Blackglass.Clip.Core.Tests;

public class TextActionsTests
{
    [Theory]
    [InlineData("hello world", "Hello World")]
    [InlineData("HELLO WORLD", "Hello World")]
    [InlineData("don't stop", "Don't Stop")]
    [InlineData("one-two three_four", "One-Two Three_Four")]
    [InlineData("3rd time", "3rd Time")]
    [InlineData("'quoted' text", "'Quoted' Text")]
    public void Proper_case_capitalises_each_word(string input, string expected)
    {
        Assert.Equal(expected, TextActions.ToProper(input));
    }

    [Fact]
    public void Dashes_become_plain_hyphens()
    {
        Assert.Equal("a-b-c-d-e-f-g-h", TextActions.DashesToHyphens("a\u2010b\u2011c\u2012d\u2013e\u2014f\u2015g\u2212h"));
    }

    [Theory]
    [InlineData(" server01 ", "server01")]
    [InlineData("\t server01\r\n", "server01")]
    [InlineData("server01", "server01")]
    [InlineData("   ", "")]
    public void Trimming_removes_space_from_both_ends(string input, string expected)
    {
        Assert.Equal(expected, TextActions.TrimSpaces(input));
    }

    [Fact]
    public void Trimming_leaves_the_lines_inside_alone()
    {
        Assert.Equal("one  \r\n    two", TextActions.TrimSpaces("  one  \r\n    two \r\n"));
    }

    [Fact]
    public void Snippets_are_tidied_without_blanks_or_repeats()
    {
        Assert.Equal(["first", "second one"], Snippets.Clean(["  first ", "", "second one", "first", "   "]));
    }

    [Fact]
    public void Snippets_stop_at_the_limit()
    {
        Assert.Equal(Snippets.MaxCount, Snippets.Clean(Enumerable.Range(1, Snippets.MaxCount + 5).Select(i => $"snippet {i}")).Count);
    }

    [Fact]
    public void Dash_clean_up_leaves_other_text_alone()
    {
        Assert.Equal("plain - text_here", TextActions.DashesToHyphens("plain - text_here"));
    }

    [Theory]
    [InlineData(
        "https://contoso.sharepoint.com/:x:/r/sites/Team/Shared%20Documents/Budget%202026.xlsx?d=w123&csf=1&web=1",
        "https://contoso.sharepoint.com/sites/Team/Shared Documents/Budget 2026.xlsx")]
    [InlineData(
        "https://contoso.sharepoint.com/:f:/r/sites/Team/Shared%20Documents/General?csf=1",
        "https://contoso.sharepoint.com/sites/Team/Shared Documents/General")]
    [InlineData(
        "https://contoso-my.sharepoint.com/personal/someone/Documents/Notes.docx?web=1",
        "https://contoso-my.sharepoint.com/personal/someone/Documents/Notes.docx")]
    [InlineData(
        "  https://contoso.sharepoint.com/:w:/r/sites/Team/Doc.docx  ",
        "https://contoso.sharepoint.com/sites/Team/Doc.docx")]
    public void SharePoint_links_are_cleaned(string input, string expected)
    {
        Assert.True(TextActions.TryCleanSharePointLink(input, out string cleaned));
        Assert.Equal(expected, cleaned);
    }

    [Theory]
    [InlineData("https://example.com/:x:/r/file.xlsx?d=1")]
    [InlineData("not a link")]
    [InlineData("")]
    public void Other_text_is_not_treated_as_a_SharePoint_link(string input)
    {
        Assert.False(TextActions.TryCleanSharePointLink(input, out string cleaned));
        Assert.Equal(input, cleaned);
    }

    [Fact]
    public void Safe_Links_address_is_unwrapped()
    {
        const string wrapped = "https://eur01.safelinks.protection.outlook.com/?url=https%3A%2F%2Fexample.com%2Fpage%3Fa%3D1%26b%3D2&data=05%7C01%7C&sdata=abc&reserved=0";
        Assert.True(TextActions.TryUnwrapSafeLink(wrapped, out string unwrapped));
        Assert.Equal("https://example.com/page?a=1&b=2", unwrapped);
    }

    [Theory]
    [InlineData("https://example.com/?url=https%3A%2F%2Fother.example")]
    [InlineData("https://eur01.safelinks.protection.outlook.com/?data=1")]
    [InlineData("some text")]
    public void Other_text_is_not_treated_as_a_Safe_Links_address(string input)
    {
        Assert.False(TextActions.TryUnwrapSafeLink(input, out string unwrapped));
        Assert.Equal(input, unwrapped);
    }
}
