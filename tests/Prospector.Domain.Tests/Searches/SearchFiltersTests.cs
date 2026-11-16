using Prospector.Domain.Searches;

namespace Prospector.Domain.Tests.Searches;

public sealed class SearchFiltersTests
{
    [Fact]
    public void Given_MessyFilters_When_FromJson_Then_NormalisesValuesKeysAndArrays()
    {
        var filters = SearchFilters.FromJson("""{"titles":["Head of Backend"," Engineering Manager "],"company":"Monzo","locations":[]}""");

        filters.CanonicalJson.ShouldBe("""{"company":"monzo","titles":["engineering manager","head of backend"]}""");
    }

    [Fact]
    public void Given_KnownFilters_When_FromJson_Then_GivesTheHashThePlatformClaySkillComputes()
    {
        // Same value the PowerShell one-liner in .agents/skills/platform-clay/SKILL.md produces for this JSON.
        var filters = SearchFilters.FromJson("""{"company":"monzo","titles":["engineering manager"]}""");

        filters.Hash.ShouldBe("9e6ff40a3d3da2ee");
    }

    [Fact]
    public void Given_DifferentSpellingsOfTheSameSlice_When_FromJson_Then_GivesTheSameHash()
    {
        var a = SearchFilters.FromJson("""{"company":"Monzo","titles":["Engineering Manager"]}""");
        var b = SearchFilters.FromJson("""{"titles":["  engineering manager"],"company":"MONZO"}""");

        b.Hash.ShouldBe(a.Hash);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"company":"  "}""")]
    [InlineData("""{"company":42}""")]
    [InlineData("""{"titles":[{"x":1}]}""")]
    [InlineData("""["monzo"]""")]
    [InlineData("""not json""")]
    public void Given_InvalidFilters_When_FromJson_Then_Throws(string json) =>
        Should.Throw<DomainException>(() => SearchFilters.FromJson(json));
}
