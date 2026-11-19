using Prospector.AgentSetup.Codex;

namespace Prospector.AgentSetup.Tests.Codex;

public sealed class TomlTests
{
    [Theory]
    [InlineData("plain", "\"plain\"")]
    [InlineData(@"C:\Users\me", @"""C:\\Users\\me""")]
    [InlineData("say \"hi\"", @"""say \""hi\""""")]
    [InlineData("tab\there\nnew", @"""tab\there\nnew""")]
    [InlineData("bell\u0007del\u007f", @"""bell\u0007del\u007F""")]
    [InlineData("Ілля", @"""\u0406\u043B\u043B\u044F""")]
    [InlineData("rocket 🚀", @"""rocket \U0001F680""")]
    public void Given_AnyString_When_Quote_Then_EscapesToAsciiBasicString(string value, string expected)
    {
        Toml.Quote(value).ShouldBe(expected);
    }

    [Theory]
    [InlineData("search-contacts", "search-contacts")]
    [InlineData("list_subroutines", "list_subroutines")]
    [InlineData("has.dot", "\"has.dot\"")]
    [InlineData("has space", "\"has space\"")]
    [InlineData("", "\"\"")]
    public void Given_AnyKey_When_QuoteKey_Then_QuotesOnlyWhenNeeded(string key, string expected)
    {
        Toml.QuoteKey(key).ShouldBe(expected);
    }

    [Fact]
    public void Given_SeveralValues_When_QuoteAll_Then_WritesAnInlineArray()
    {
        Toml.QuoteAll(["a", @"b\c"]).ShouldBe("""["a", "b\\c"]""");
    }
}
