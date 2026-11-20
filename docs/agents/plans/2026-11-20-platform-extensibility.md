# Platform extensibility implementation plan

Status: done
Date: 2026-11-20

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remove the hardcoded LinkedIn and Clay knowledge from the domain, use cases and MCP contract, so a new people source needs no server code and a new identity host needs one class and one DI line.

**Architecture:** A `PlatformId` slug names both search sources and the platform part of a `ProfileKey`. Profile URLs are turned into keys by `IProfileIdentifier` implementations (one per identity host) behind a `ProfileKeyResolver`, which falls back to `source:externalId`. The source travels as data from the MCP tools down to `Search` and `Prospect`.

**Tech Stack:** .NET 11, EF Core + SQLite, xUnit, ModelContextProtocol SDK.

**Spec:** [2026-11-20-platform-extensibility.md](../specs/2026-11-20-platform-extensibility.md)

## Global Constraints

- Stored keys keep the `platform:id` text format. No data migration; `linkedin:` and `clay:` rows must still load.
- Exactly one schema change: `Prospects.ClayId` becomes `ExternalId`. Changed during execution on the user's instruction: the database was unused, so `InitialCreate` was regenerated instead of adding a rename migration, and Review Focus 4 and the rename steps of Task 3 no longer apply.
- `Prospector.Domain` has no packages and no knowledge of any specific platform after this change.
- The `prospector` MCP server never calls a platform.
- Slug format: lowercase letters, digits and hyphens (`[a-z0-9-]+`), trimmed and lowercased on input.
- No source registry: any valid slug starts a search.
- Do not commit. The working tree holds the user's uncommitted rename; each task ends with a test run instead.
- Shell commands: literal paths, no variables or subshells (`docs/agents/rules/agent-environment.md`).

## Review Focus

1. **Source spelled differently** (`Clay`, ` clay `): must resume the same search, not fork a slice. Tests: Task 1 (`PlatformId`), Task 2 (`CommitSearchPage`).
2. **Keys stored before this change** (`linkedin:john-doe-123`, `clay:abc`): must still parse. Test: Task 1.
3. **External ids with a colon or padding** (`clay:abc:def`, ` abc `): must round-trip through storage unchanged in meaning. Test: Task 1.
4. **Existing database with `ClayId` values**: the migration must keep them under `ExternalId`. Test: Task 3.
5. **Profile URL on a platform nobody identifies** (`github.com/jane`) with no external id: a clear error naming what is missing, not a crash or a silent skip. Test: Task 2.

---

## File structure

| File | Change | Responsibility |
|---|---|---|
| `src/Prospector.Domain/Platforms/PlatformId.cs` | create | Slug value object |
| `src/Prospector.Domain/People/ProfileKey.cs` | rewrite | Platform-neutral `platform:id` key |
| `src/Prospector.Domain/Searches/SearchSources.cs` | delete | |
| `src/Prospector.Domain/Searches/Search.cs` | modify | `Source` is a `PlatformId` |
| `src/Prospector.Domain/Prospects/Prospect.cs`, `ProspectProfile.cs` | modify | `Source` is a `PlatformId`; `ClayId` → `ExternalId` |
| `src/Prospector.Application/Platforms/IProfileIdentifier.cs` | create | Port: URL → key for one identity host |
| `src/Prospector.Application/Platforms/ProfileKeyResolver.cs` | create | URL first, then `source:externalId` |
| `src/Prospector.Application/Platforms/LinkedIn/LinkedInProfileIdentifier.cs` | create | LinkedIn URL rules |
| `src/Prospector.Application/Searches/*` | modify | Source as input; `ExternalId` |
| `src/Prospector.Infrastructure/Persistence/PlatformIdConverter.cs` | create | Stores the slug as text |
| `src/Prospector.Infrastructure/Persistence/Migrations/*RenameProspectClayIdToExternalId*` | create | Column rename |
| `src/Prospector.Mcp/Tools/SearchTools.cs` | modify | `source` parameter, neutral descriptions |
| `.agents/skills/scout/SKILL.md`, `.agents/skills/platform-clay/SKILL.md` | modify | Source-neutral flow; pack contract |
| `docs/guide/platforms.md` | create | Concepts and "add a platform" checklist |

---

### Task 1: Domain goes platform-neutral

**Files:**
- Create: `src/Prospector.Domain/Platforms/PlatformId.cs`, `tests/Prospector.Domain.Tests/Platforms/PlatformIdTests.cs`
- Modify: `src/Prospector.Domain/People/ProfileKey.cs`, `Searches/Search.cs`, `Prospects/Prospect.cs`, `Prospects/ProspectProfile.cs`
- Delete: `src/Prospector.Domain/Searches/SearchSources.cs`
- Test: `tests/Prospector.Domain.Tests/People/ProfileKeyTests.cs`, `Prospects/ProspectTests.cs`, `Searches/SearchTests.cs`

**Interfaces:**
- Produces: `PlatformId.From(string? value)`, `PlatformId.Value`; `ProfileKey.Create(PlatformId platform, string? id)`, `ProfileKey.Parse(string value)`, `ProfileKey.Platform`, `ProfileKey.Id`, `ProfileKey.Value`; `Search.Start(PlatformId source, SearchFilters filters, DateTimeOffset createdAt)`, `Search.Source : PlatformId`; `Prospect.Discover(ProfileKey key, ProspectProfile profile, PlatformId source, int? targetJobId, DateTimeOffset discoveredAt)`, `Prospect.Source : PlatformId`, `Prospect.ExternalId`; `ProspectProfile(Name, Title, CompanyName, Location, ProfileUrl, ExternalId)`.

- [ ] **Step 1: Write the failing tests**

`tests/Prospector.Domain.Tests/Platforms/PlatformIdTests.cs`:

```csharp
using Prospector.Domain.Platforms;

namespace Prospector.Domain.Tests.Platforms;

public sealed class PlatformIdTests
{
    [Theory]
    [InlineData("clay")]
    [InlineData("Clay")]
    [InlineData("  CLAY  ")]
    public void From_AnySpellingOfTheSameName_GivesTheSameId(string value) =>
        Assert.Equal(PlatformId.From("clay"), PlatformId.From(value));

    [Theory]
    [InlineData("hacker-news")]
    [InlineData("y2k")]
    public void From_LettersDigitsAndHyphens_AreAccepted(string value) =>
        Assert.Equal(value, PlatformId.From(value).Value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("clay:1")]
    [InlineData("job board")]
    [InlineData("linkedin.com")]
    public void From_NotASlug_Throws(string? value) =>
        Assert.Throws<DomainException>(() => PlatformId.From(value));
}
```

Replace `tests/Prospector.Domain.Tests/People/ProfileKeyTests.cs`:

```csharp
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Domain.Tests.People;

public sealed class ProfileKeyTests
{
    private static readonly PlatformId Clay = PlatformId.From("clay");

    [Fact]
    public void Create_JoinsPlatformAndTrimmedId()
    {
        var key = ProfileKey.Create(Clay, " abc-1 ");

        Assert.Equal("clay:abc-1", key.Value);
        Assert.Equal(Clay, key.Platform);
        Assert.Equal("abc-1", key.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NoId_Throws(string? id) =>
        Assert.Throws<DomainException>(() => ProfileKey.Create(Clay, id));

    [Fact]
    public void Create_SamePlatformAndId_AreEqual() =>
        Assert.Equal(ProfileKey.Create(Clay, "abc"), ProfileKey.Create(PlatformId.From("CLAY"), "abc"));

    [Theory]
    [InlineData("linkedin:john-doe-123")]
    [InlineData("clay:abc")]
    [InlineData("github:jane")]
    public void Parse_AnyPlatform_RoundTrips(string stored) =>
        Assert.Equal(stored, ProfileKey.Parse(stored).Value);

    [Fact]
    public void Parse_IdContainingAColon_KeepsTheWholeId()
    {
        var key = ProfileKey.Parse("clay:abc:def");

        Assert.Equal("clay", key.Platform.Value);
        Assert.Equal("abc:def", key.Id);
    }

    [Theory]
    [InlineData("jane")]
    [InlineData("linkedin:")]
    [InlineData(":jane")]
    [InlineData("not a slug:jane")]
    public void Parse_NotAKey_Throws(string value) =>
        Assert.Throws<DomainException>(() => ProfileKey.Parse(value));
}
```

In `ProspectTests.cs`, add `using Prospector.Domain.Platforms;` and replace `NewProspect`:

```csharp
    private static Prospect NewProspect() => Prospect.Discover(
        ProfileKey.Create(PlatformId.From("linkedin"), "jane"),
        new ProspectProfile("Jane Doe", "EM", "Monzo", "London", "linkedin.com/in/jane", ExternalId: null),
        PlatformId.From("clay"),
        targetJobId: null,
        Now);
```

In `SearchTests.cs`, add `using Prospector.Domain.Platforms;` and replace the two helpers:

```csharp
    private static readonly PlatformId Clay = PlatformId.From("clay");

    private static Search NewSearch() =>
        Search.Start(Clay, SearchFilters.FromJson("""{"company":"monzo"}"""), Now);

    private static List<ProfileKey> Keys(int count, int offset = 0) =>
        Enumerable.Range(offset, count).Select(i => ProfileKey.Create(Clay, $"c{i}")).ToList();
```

- [ ] **Step 2: Run to verify failure**

Run: `dotnet test tests/Prospector.Domain.Tests`
Expected: build errors, `PlatformId` and `ProfileKey.Create` not found.

- [ ] **Step 3: Implement**

`src/Prospector.Domain/Platforms/PlatformId.cs`:

```csharp
namespace Prospector.Domain.Platforms;

/// <summary>
/// Short name of a platform, e.g. <c>clay</c> or <c>linkedin</c>. It names the source of a search
/// and the platform part of a key such as <c>linkedin:john-doe-123</c>.
/// </summary>
public sealed record PlatformId
{
    private PlatformId(string value) => Value = value;

    public string Value { get; }

    /// <summary>Trims and lowercases, so any spelling of a name is the same platform.</summary>
    public static PlatformId From(string? value)
    {
        var slug = value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (slug.Length == 0 || !slug.All(IsSlugCharacter))
        {
            throw new DomainException($"'{value}' is not a platform name. Use lowercase letters, digits and hyphens, e.g. 'clay'.");
        }

        return new PlatformId(slug);
    }

    public override string ToString() => Value;

    private static bool IsSlugCharacter(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
}
```

Replace `src/Prospector.Domain/People/ProfileKey.cs`:

```csharp
using Prospector.Domain.Platforms;

namespace Prospector.Domain.People;

/// <summary>
/// Stable identity of one person's profile, used to deduplicate people across searches and sources.
/// Stored as <c>&lt;platform&gt;:&lt;id&gt;</c>, e.g. <c>linkedin:john-doe-123</c>.
/// </summary>
public sealed record ProfileKey
{
    private const char Separator = ':';

    private ProfileKey(PlatformId platform, string id)
    {
        Platform = platform;
        Id = id;
    }

    public PlatformId Platform { get; }

    /// <summary>The profile's id on <see cref="Platform"/>, in the spelling that platform's rules produce.</summary>
    public string Id { get; }

    public string Value => $"{Platform.Value}{Separator}{Id}";

    public static ProfileKey Create(PlatformId platform, string? id)
    {
        var trimmed = id?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"A '{platform}' profile key needs an id.");
        }

        return new ProfileKey(platform, trimmed);
    }

    /// <summary>Restores a key from its stored text. The id may itself contain the separator.</summary>
    public static ProfileKey Parse(string value)
    {
        var separatorAt = value.IndexOf(Separator);
        if (separatorAt <= 0)
        {
            throw new DomainException($"Unknown profile key format: '{value}'.");
        }

        return Create(PlatformId.From(value[..separatorAt]), value[(separatorAt + 1)..]);
    }

    public override string ToString() => Value;
}
```

Delete `src/Prospector.Domain/Searches/SearchSources.cs`.

`Search.cs`: add `using Prospector.Domain.Platforms;`, change `public string Source` to `public PlatformId Source { get; private set; } = null!;` and `Start(string source, ...)` to `Start(PlatformId source, ...)`.

`Prospect.cs`: add `using Prospector.Domain.Platforms;`; `ClayId` property → `public string? ExternalId { get; private set; }` with summary `/// <summary>The record's id on <see cref="Source"/>.</summary>`; `Source` → `PlatformId`; `Discover(..., PlatformId source, ...)`; `ExternalId = profile.ExternalId?.Trim(),`.

`ProspectProfile.cs`: last parameter `string? ExternalId`.

- [ ] **Step 4: Run to verify pass**

Run: `dotnet test tests/Prospector.Domain.Tests`
Expected: all pass.

---

### Task 2: Profile identifiers, resolver and source-aware use cases

**Files:**
- Create: `src/Prospector.Application/Platforms/IProfileIdentifier.cs`, `ProfileKeyResolver.cs`, `LinkedIn/LinkedInProfileIdentifier.cs`
- Create: `tests/Prospector.Application.Tests/Platforms/LinkedInProfileIdentifierTests.cs`, `ProfileKeyResolverTests.cs`
- Modify: `src/Prospector.Application/Searches/DiscoveredPerson.cs`, `CommitSearchPageCommand.cs`, `CommitSearchPage.cs`, `GetSearchState.cs`, `ISearchRepository.cs`, `src/Prospector.Application/DependencyInjection.cs`
- Test: `tests/Prospector.Application.Tests/Searches/CommitSearchPageTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces: `IProfileIdentifier.TryIdentify(Uri profileUrl) : ProfileKey?`; `ProfileKeyResolver(IEnumerable<IProfileIdentifier>)` with `Resolve(PlatformId source, string? profileUrl, string? externalId) : ProfileKey`; `DiscoveredPerson(Name, Title, Company, Location, ProfileUrl, ExternalId)`; `CommitSearchPageCommand(Source, FiltersJson, PageNo, CursorIn, CursorOut, Restarted, TargetJobId, Results)`; `GetSearchState.HandleAsync(string source, string filtersJson, CancellationToken)`; `ISearchRepository.FindByHashAsync(PlatformId source, string filtersHash, CancellationToken)`.

- [ ] **Step 1: Write the failing tests**

`tests/Prospector.Application.Tests/Platforms/LinkedInProfileIdentifierTests.cs`:

```csharp
using Prospector.Application.Platforms.LinkedIn;

namespace Prospector.Application.Tests.Platforms;

public sealed class LinkedInProfileIdentifierTests
{
    private readonly LinkedInProfileIdentifier _identifier = new();

    [Theory]
    [InlineData("https://www.linkedin.com/in/John-Doe-123/?trk=x")]
    [InlineData("http://linkedin.com/in/john-doe-123")]
    [InlineData("https://uk.linkedin.com/in/JOHN-DOE-123/details/experience/")]
    public void TryIdentify_AnySpellingOfTheSameProfile_GivesTheSameKey(string url) =>
        Assert.Equal("linkedin:john-doe-123", _identifier.TryIdentify(new Uri(url))?.Value);

    [Theory]
    [InlineData("https://www.linkedin.com/company/monzo")]
    [InlineData("https://www.linkedin.com/in/")]
    [InlineData("https://example.com/in/john-doe")]
    [InlineData("https://notlinkedin.com/in/john-doe")]
    public void TryIdentify_NotALinkedInProfile_ReturnsNull(string url) =>
        Assert.Null(_identifier.TryIdentify(new Uri(url)));
}
```

`tests/Prospector.Application.Tests/Platforms/ProfileKeyResolverTests.cs`:

```csharp
using Prospector.Application.Platforms;
using Prospector.Application.Platforms.LinkedIn;
using Prospector.Domain;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Tests.Platforms;

public sealed class ProfileKeyResolverTests
{
    private static readonly PlatformId Clay = PlatformId.From("clay");

    private readonly ProfileKeyResolver _resolver = new([new LinkedInProfileIdentifier()]);

    [Fact]
    public void Resolve_RecognisedUrlAndExternalId_PrefersTheUrl() =>
        Assert.Equal("linkedin:jane", _resolver.Resolve(Clay, "https://www.linkedin.com/in/Jane/", "c-1").Value);

    [Theory]
    [InlineData("linkedin.com/in/jane")]
    [InlineData("  www.linkedin.com/in/jane  ")]
    public void Resolve_UrlWithoutScheme_IsStillRecognised(string url) =>
        Assert.Equal("linkedin:jane", _resolver.Resolve(Clay, url, null).Value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://github.com/jane")]
    [InlineData("not a url at all")]
    public void Resolve_NoRecognisedUrl_FallsBackToTheSourceId(string? url) =>
        Assert.Equal("clay:c-1", _resolver.Resolve(Clay, url, " c-1 ").Value);

    [Fact]
    public void Resolve_SamePersonFromTwoSources_GivesOneKey() =>
        Assert.Equal(
            _resolver.Resolve(Clay, "linkedin.com/in/jane", "c-1"),
            _resolver.Resolve(PlatformId.From("apollo"), "https://linkedin.com/in/JANE", "a-9"));

    [Theory]
    [InlineData("https://github.com/jane", null)]
    [InlineData(null, "  ")]
    public void Resolve_NeitherRecognisedUrlNorExternalId_ThrowsNamingWhatIsMissing(string? url, string? externalId)
    {
        var error = Assert.Throws<DomainException>(() => _resolver.Resolve(Clay, url, externalId));

        Assert.Contains("profile URL", error.Message);
        Assert.Contains("external id", error.Message);
    }
}
```

In `CommitSearchPageTests.cs`: add usings `Prospector.Application.Platforms`, `Prospector.Application.Platforms.LinkedIn`, `Prospector.Domain.Platforms`; change the first test's known key to `ProfileKey.Create(PlatformId.From("linkedin"), "already-known")`; replace `Handler`, `Page`, `Person` and `FakeSearches.FindByHashAsync`, and add two tests:

```csharp
    [Fact]
    public async Task HandleAsync_SameFiltersOnTwoSources_AreTwoSearches()
    {
        await Handler().HandleAsync(Page(1, cursorOut: "t", Person("Jane", "linkedin.com/in/jane")) with { Source = "clay" }, CancellationToken.None);
        await Handler().HandleAsync(Page(1, cursorOut: "t", Person("John", "linkedin.com/in/john")) with { Source = "apollo" }, CancellationToken.None);

        Assert.Equal(["clay", "apollo"], _searches.Added.Select(s => s.Source.Value));
    }

    [Fact]
    public async Task HandleAsync_SourceSpelledDifferently_ContinuesTheSameSearch()
    {
        await Handler().HandleAsync(Page(1, cursorOut: "t", Person("Jane", "linkedin.com/in/jane")), CancellationToken.None);
        await Handler().HandleAsync(Page(2, cursorOut: "u", Person("John", "linkedin.com/in/john")) with { Source = " Clay " }, CancellationToken.None);

        Assert.Equal(2, Assert.Single(_searches.Added).Pages.Count);
    }

    [Fact]
    public async Task HandleAsync_PersonWithOnlyAnExternalId_IsKeyedByTheSource()
    {
        await Handler().HandleAsync(
            Page(1, cursorOut: "t", new DiscoveredPerson("Jane", null, null, null, ProfileUrl: null, ExternalId: "c-1")),
            CancellationToken.None);

        var prospect = Assert.Single(_prospects.Added);
        Assert.Equal("clay:c-1", prospect.Key.Value);
        Assert.Equal("c-1", prospect.ExternalId);
        Assert.Equal("clay", prospect.Source.Value);
    }

    private CommitSearchPage Handler() => new(
        _searches,
        _known,
        _prospects,
        new ProfileKeyResolver([new LinkedInProfileIdentifier()]),
        _unitOfWork,
        new FixedTimeProvider(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero)));

    private static CommitSearchPageCommand Page(int pageNo, string? cursorOut, params DiscoveredPerson[] people) =>
        new("clay", Filters, pageNo, CursorIn: null, cursorOut, Restarted: false, TargetJobId: null, people);

    private static DiscoveredPerson Person(string name, string profileUrl) =>
        new(name, Title: null, Company: "Monzo", Location: null, profileUrl, ExternalId: null);
```

```csharp
        public Task<Search?> FindByHashAsync(PlatformId source, string filtersHash, CancellationToken cancellationToken) =>
            Task.FromResult(Added.SingleOrDefault(s => s.Source == source && s.FiltersHash == filtersHash));
```

- [ ] **Step 2: Run to verify failure**

Run: `dotnet test tests/Prospector.Application.Tests`
Expected: build errors, `Prospector.Application.Platforms` not found.

- [ ] **Step 3: Implement**

`src/Prospector.Application/Platforms/IProfileIdentifier.cs`:

```csharp
using Prospector.Domain.People;

namespace Prospector.Application.Platforms;

/// <summary>
/// Knows one platform's profile URLs. Add an implementation (and register it) for each platform
/// whose profile URL should identify a person whichever source found them.
/// </summary>
public interface IProfileIdentifier
{
    /// <summary>The key of the profile this URL points to, or null when it is not a profile on this platform.</summary>
    ProfileKey? TryIdentify(Uri profileUrl);
}
```

`src/Prospector.Application/Platforms/LinkedIn/LinkedInProfileIdentifier.cs`:

```csharp
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Platforms.LinkedIn;

/// <summary><c>https://www.linkedin.com/in/John-Doe-123/?trk=x</c> becomes <c>linkedin:john-doe-123</c>.</summary>
public sealed class LinkedInProfileIdentifier : IProfileIdentifier
{
    private const string Host = "linkedin.com";
    private const string ProfileSegment = "in";

    private static readonly PlatformId Platform = PlatformId.From("linkedin");

    public ProfileKey? TryIdentify(Uri profileUrl)
    {
        if (!IsLinkedInHost(profileUrl.Host))
        {
            return null;
        }

        var segments = profileUrl.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2 || !segments[0].Equals(ProfileSegment, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var slug = Uri.UnescapeDataString(segments[1]).Trim().ToLowerInvariant();
        return slug.Length == 0 ? null : ProfileKey.Create(Platform, slug);
    }

    private static bool IsLinkedInHost(string host) =>
        host.Equals(Host, StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith("." + Host, StringComparison.OrdinalIgnoreCase);
}
```

`src/Prospector.Application/Platforms/ProfileKeyResolver.cs`:

```csharp
using Prospector.Domain;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Platforms;

/// <summary>
/// Picks the most stable key for a discovered person: a profile URL some platform recognises first,
/// so the same person found on two sources is one key; otherwise the source's own id for them.
/// </summary>
public sealed class ProfileKeyResolver(IEnumerable<IProfileIdentifier> identifiers)
{
    private const string SchemeSeparator = "://";

    public ProfileKey Resolve(PlatformId source, string? profileUrl, string? externalId)
    {
        var identified = Identify(profileUrl);
        if (identified is not null)
        {
            return identified;
        }

        if (string.IsNullOrWhiteSpace(externalId))
        {
            throw new DomainException($"A person from '{source}' needs a recognised profile URL or an external id.");
        }

        return ProfileKey.Create(source, externalId);
    }

    private ProfileKey? Identify(string? profileUrl)
    {
        var url = ParseUrl(profileUrl);
        return url is null
            ? null
            : identifiers.Select(identifier => identifier.TryIdentify(url)).FirstOrDefault(key => key is not null);
    }

    /// <summary>Sources often return URLs without a scheme (<c>linkedin.com/in/jane</c>).</summary>
    private static Uri? ParseUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var candidate = url.Trim();
        if (!candidate.Contains(SchemeSeparator, StringComparison.Ordinal))
        {
            candidate = Uri.UriSchemeHttps + SchemeSeparator + candidate;
        }

        return Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ? uri : null;
    }
}
```

`DiscoveredPerson.cs`:

```csharp
namespace Prospector.Application.Searches;

/// <summary>
/// One person as the search source returned them. Needs a profile URL a platform recognises,
/// or <paramref name="ExternalId"/>: the source's own id for this person.
/// </summary>
public sealed record DiscoveredPerson(
    string Name,
    string? Title,
    string? Company,
    string? Location,
    string? ProfileUrl,
    string? ExternalId);
```

`CommitSearchPageCommand.cs`: add `string Source,` as the first parameter.

`ISearchRepository.cs`: add `using Prospector.Domain.Platforms;`; `FindByHashAsync(PlatformId source, string filtersHash, CancellationToken cancellationToken)`.

`GetSearchState.cs`:

```csharp
using Prospector.Domain.Platforms;
using Prospector.Domain.Searches;

namespace Prospector.Application.Searches;

/// <summary>Tells an agent where a search slice stopped, so it resumes instead of repeating pages.</summary>
public sealed class GetSearchState(ISearchRepository searches, TimeProvider clock)
{
    public async Task<SearchState> HandleAsync(string source, string filtersJson, CancellationToken cancellationToken)
    {
        var filters = SearchFilters.FromJson(filtersJson);
        var search = await searches.FindByHashAsync(PlatformId.From(source), filters.Hash, cancellationToken);
        return search is null ? SearchState.NotStarted(filters) : SearchState.Of(search, clock.GetUtcNow());
    }
}
```

`CommitSearchPage.cs`: add usings `Prospector.Application.Platforms`, `Prospector.Domain.Platforms`; add constructor parameter `ProfileKeyResolver profileKeys` after `prospects`; body:

```csharp
        var now = clock.GetUtcNow();
        var source = PlatformId.From(command.Source);
        var search = await FindOrStartSearchAsync(source, SearchFilters.FromJson(command.FiltersJson), now, cancellationToken);

        var returned = command.Results
            .Select(person => (Person: person, Key: profileKeys.Resolve(source, person.ProfileUrl, person.ExternalId)))
            .DistinctBy(entry => entry.Key)
            .ToList();
```

`Prospect.Discover(entry.Key, ToProfile(entry.Person), source, command.TargetJobId, now)`; `FindOrStartSearchAsync(PlatformId source, SearchFilters filters, ...)` uses `source` in both `FindByHashAsync` and `Search.Start`; `ToProfile` passes `person.ExternalId`.

`DependencyInjection.cs`: add usings for `Prospector.Application.Platforms` and `.LinkedIn`; before the search use cases:

```csharp
        // One line per platform whose profile URLs identify people.
        services.AddSingleton<IProfileIdentifier, LinkedInProfileIdentifier>();
        services.AddSingleton<ProfileKeyResolver>();
```

- [ ] **Step 4: Run to verify pass**

Run: `dotnet test tests/Prospector.Application.Tests`
Expected: all pass.

---

### Task 3: Persistence

**Files:**
- Create: `src/Prospector.Infrastructure/Persistence/PlatformIdConverter.cs`, migration `RenameProspectClayIdToExternalId`
- Modify: `ProspectorDbContext.cs`, `Repositories/SearchRepository.cs`, `db/schema.sql` (generated)
- Test: `tests/Prospector.Infrastructure.Tests/Persistence/SearchPersistenceTests.cs`, `MigrationsTests.cs`

**Interfaces:**
- Consumes: `PlatformId`, `ISearchRepository.FindByHashAsync(PlatformId, ...)`.

- [ ] **Step 1: Update the tests**

`SearchPersistenceTests.cs`: add `using Prospector.Domain.Platforms;`, a field `private static readonly PlatformId Clay = PlatformId.From("clay");` and `private static readonly PlatformId LinkedIn = PlatformId.From("linkedin");`; replace `SearchSources.Clay` with `Clay`, the `"clay"` source argument of `Prospect.Discover` with `Clay`, `ProfileKey.From("linkedin.com/in/<x>", null)` with `ProfileKey.Create(LinkedIn, "<x>")` and `ProfileKey.From(null, id)` with `ProfileKey.Create(Clay, id)`. Add:

```csharp
    [Fact]
    public async Task FindByHash_SameFiltersOnAnotherSource_IsNotFound()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveFirstPageAsync(database);

        await using var context = database.NewContext();
        var search = await new SearchRepository(context).FindByHashAsync(PlatformId.From("apollo"), Filters.Hash, CancellationToken.None);

        Assert.Null(search);
    }

    [Fact]
    public async Task Prospect_SourceAndExternalId_RoundTrip()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await using (var context = database.NewContext())
        {
            context.Prospects.Add(Prospect.Discover(
                ProfileKey.Create(Clay, "c-1"), new ProspectProfile("Jane", null, null, null, null, "c-1"), Clay, null, Now));
            await context.SaveChangesAsync();
        }

        await using var readContext = database.NewContext();
        var prospect = Assert.Single(readContext.Prospects);

        Assert.Equal(Clay, prospect.Source);
        Assert.Equal("c-1", prospect.ExternalId);
    }
```

Add to `MigrationsTests.cs` (adapting to that file's existing helpers) a test that migrates a fresh in-memory database to `InitialCreate` only, inserts a `Prospects` row with `"ClayId" = 'c-1'` by raw SQL, runs the remaining migrations and asserts `SELECT "ExternalId" FROM "Prospects"` returns `c-1`.

- [ ] **Step 2: Run to verify failure**

Run: `dotnet test tests/Prospector.Infrastructure.Tests`
Expected: build errors (repository signature), then after Step 3's code the pending-model-changes test fails until the migration exists.

- [ ] **Step 3: Implement**

`PlatformIdConverter.cs`:

```csharp
using Prospector.Domain.Platforms;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Prospector.Infrastructure.Persistence;

/// <summary>Stores a <see cref="PlatformId"/> as its text value, e.g. <c>clay</c>.</summary>
internal sealed class PlatformIdConverter() : ValueConverter<PlatformId, string>(id => id.Value, value => PlatformId.From(value));
```

`ProspectorDbContext.ConfigureConventions`: add `configurationBuilder.Properties<PlatformId>().HaveConversion<PlatformIdConverter>();` (and the `using`). Update the `ProfileKeyConverter` summary only if it names a format that is no longer the only one.

`SearchRepository.FindByHashAsync(PlatformId source, ...)`: signature only; the predicate `s.Source == source` stays.

- [ ] **Step 4: Create the migration**

Run: `dotnet ef migrations add RenameProspectClayIdToExternalId --project src/Prospector.Infrastructure --startup-project src/Prospector.Infrastructure --output-dir Persistence/Migrations`

Open the generated migration. `Up` must be exactly one `migrationBuilder.RenameColumn(name: "ClayId", table: "Prospects", newName: "ExternalId");` and `Down` the reverse. If EF scaffolded `DropColumn` + `AddColumn`, replace them with the rename: a drop would delete stored ids.

- [ ] **Step 5: Regenerate the schema snapshot**

Run: `dotnet ef migrations script --project src/Prospector.Infrastructure --startup-project src/Prospector.Infrastructure --output db/schema.sql`

- [ ] **Step 6: Run to verify pass**

Run: `dotnet test tests/Prospector.Infrastructure.Tests`
Expected: all pass, including the pending-model-changes test and the rename-keeps-data test.

---

### Task 4: MCP contract

**Files:**
- Modify: `src/Prospector.Mcp/Tools/SearchTools.cs`

**Interfaces:**
- Consumes: `GetSearchState.HandleAsync(string source, string filtersJson, CancellationToken)`, `CommitSearchPageCommand(Source, ...)`.

- [ ] **Step 1: Implement**

Add a shared description and a `source` parameter as the first parameter of both tools; remove every mention of Clay and LinkedIn:

```csharp
    private const string SourceDescription =
        "Platform the search runs on, as a short lowercase name, e.g. \"clay\". Use the name the platform's skill gives; " +
        "the same filters on another source are a different search.";
```

- `get_search_state` description: `"Call before every search on a source. Returns whether this filter slice ran before, whether it can run now, the next page number and the cursor (cursorOut) to continue from. If canRun is false, the slice is exhausted: pick another slice."`
- `commit_search_page` description: `"Save one fetched page immediately, before evaluating anyone. In one transaction it stores the page and its cursor, records every returned profile, and creates a New prospect for each person not already known. Returns the new prospect ids and the search status. A conflict error means another session saved this page: call get_search_state again."`
- `cursorIn`: `"Cursor sent to the source for this page (the previous cursorOut), verbatim. Null for the first page."`
- `cursorOut`: `"Cursor the source returned for the next page, verbatim. Null when the source has no more pages."`
- `restarted`: `"True when a rejected cursor forced a restart from the source's first page."`
- `results`: `"Every person on the page. Each needs profileUrl (a profile link, e.g. LinkedIn) or externalId (the source's own id for the person); send both when the source gives both."`

Pass `source` to `getSearchState.HandleAsync(source, filters.GetRawText(), cancellationToken)` and as the first argument of `CommitSearchPageCommand`.

- [ ] **Step 2: Build and test everything**

Run: `dotnet build` then `dotnet test`
Expected: 0 warnings introduced, all tests pass.

---

### Task 5: Skills and documentation

**Files:**
- Modify: `.agents/skills/scout/SKILL.md`, `.agents/skills/platform-clay/SKILL.md`
- Create: `docs/guide/platforms.md`
- Modify: `docs/guide/architecture.md`, `mcp-server.md`, `README.md`, `roadmap.md`
- Modify: spec and this plan (`Status: done`)

- [ ] **Step 1: `platform-clay`**. Add under the title: `Source name for the \`prospector\` tools: \`clay\`.` Rewrite `People identity`: send `profileUrl` (the LinkedIn URL as Clay returns it) and `externalId` (Clay's id for the person); each person needs at least one; the server derives the dedupe key (link to `docs/guide/platforms.md`).

- [ ] **Step 2: `scout`**. Frontmatter: description no longer says "using Clay"; `argument-hint` gains `[--source <platform>]`. Replace the "Load the `platform-clay` skill" line with: the source is `--source` (default `clay`); load `platform-<source>` and stop if it does not exist. Steps refer to the pack's sections by name (`Building a search`, `Cursors`, `People identity`) instead of Clay tools; `get_search_state` and `commit_search_page` are called with `source`; people are sent as `name, title, company, location, profileUrl, externalId`.

- [ ] **Step 3: `platforms.md`**. Sections: what a platform is (the two roles, with Clay and LinkedIn as the examples), how a person gets a key (URL first, then `source:externalId`, pointing at `ProfileKeyResolver`), what a platform pack contains, the "add a platform" checklist (skill with the five named sections; MCP server entry in `ServerCatalog` and tool lists in `.agents/permissions.json`; identifier class + DI line only for identity hosts; re-run setup), and what stays out (no source registry, no server-side connectors).

- [ ] **Step 4: Other docs**. `architecture.md`: replace the "Profile keys" bullet with one that states keys are `platform:id` and links to `platforms.md`; add a `Platforms` mention to the Application row example. `mcp-server.md`: `commit_search_page` row says "one page from a source". `README.md`: add the `platforms.md` link; Clay named as the current source. `roadmap.md`: move "platforms as packs" out of "Now" into the "what exists today" paragraph, and promote job search to "Now".

- [ ] **Step 5: Verify**. Search the repository (excluding `Migrations/` and `db/schema.sql`) for `ClayId`, `clayId`, `SearchSources` and `TryFromLinkedInUrl`: no hits outside this plan and the spec. Run `dotnet build` and `dotnet test` once more. Set `Status: done` in the spec and this plan.
