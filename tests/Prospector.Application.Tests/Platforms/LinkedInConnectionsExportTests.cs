using Prospector.Application.People;
using Prospector.Application.Platforms;
using Prospector.Application.Platforms.LinkedIn;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Tests.Platforms;

public sealed class LinkedInConnectionsExportTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Given_ExportWithNotesAboveTheHeader_When_TryRead_Then_ReadsEveryConnection(string lineEnding)
    {
        var content = string.Join(
            lineEnding,
            "Notes:",
            "\"When exporting your connection data, you may notice that some of the email addresses are missing. Learn more, here.\"",
            string.Empty,
            Header,
            "Jane,Doe,https://www.linkedin.com/in/Jane-Doe-1,,Monzo,Engineering Manager,20 Nov 2026",
            "Sam,Roe,https://www.linkedin.com/in/sam-roe,sam@example.com,Wise,Staff Engineer,05 Mar 2019",
            string.Empty,
            string.Empty);

        var report = _export.TryRead(content);

        report.ShouldNotBeNull();
        report.Connections.ShouldBe(
        [
            new ReportedConnection(
                Key("jane-doe-1"), new DateOnly(2026, 11, 20), "Jane Doe", "Engineering Manager", "Monzo",
                "https://www.linkedin.com/in/Jane-Doe-1"),
            new ReportedConnection(
                Key("sam-roe"), new DateOnly(2019, 3, 5), "Sam Roe", "Staff Engineer", "Wise", "https://www.linkedin.com/in/sam-roe"),
        ]);
        report.UnreadableRows.ShouldBe(0);
    }

    [Fact]
    public void Given_RowWithoutANameOrAJob_When_TryRead_Then_ReadsTheConnectionWithoutThem()
    {
        var content = Export(" , ,https://www.linkedin.com/in/jane,,, ,20 Nov 2026");

        var report = _export.TryRead(content);

        report.ShouldNotBeNull();
        var connection = report.Connections.ShouldHaveSingleItem();
        connection.Profile.ShouldBe(Key("jane"));
        connection.Name.ShouldBeNull();
        connection.Title.ShouldBeNull();
        connection.Company.ShouldBeNull();
        report.UnreadableRows.ShouldBe(0);
    }

    [Fact]
    public void Given_FieldsWithCommasAndQuotes_When_TryRead_Then_KeepsTheColumnsApart()
    {
        var content = Export(
            "Mo,\"Khalid, Jr.\",https://www.linkedin.com/in/mo-khalid,,\"Acme, Inc.\",\"Engineer \"\"Platform\"\", EMEA\",17 Nov 2026");

        var report = _export.TryRead(content);

        report.ShouldNotBeNull();
        report.Connections.ShouldHaveSingleItem().ShouldBe(new ReportedConnection(
            Key("mo-khalid"), new DateOnly(2026, 11, 17), "Mo Khalid, Jr.", "Engineer \"Platform\", EMEA", "Acme, Inc.",
            "https://www.linkedin.com/in/mo-khalid"));
    }

    [Fact]
    public void Given_ColumnsInAnotherOrder_When_TryRead_Then_FindsThemByName()
    {
        var content = "Connected On,First Name,url\n20 Nov 2026,Jane,https://www.linkedin.com/in/jane";

        var report = _export.TryRead(content);

        report.ShouldNotBeNull();
        report.Connections.ShouldHaveSingleItem().ShouldBe(new ReportedConnection(
            Key("jane"), new DateOnly(2026, 11, 20), "Jane", Title: null, Company: null, "https://www.linkedin.com/in/jane"));
    }

    [Theory]
    [InlineData("Jane,Doe,,,Monzo,Engineering Manager,20 Nov 2026")]
    [InlineData("Jane,Doe,https://example.com/jane,,Monzo,Engineering Manager,20 Nov 2026")]
    [InlineData("Jane,Doe,https://www.linkedin.com/in/jane,,Monzo,Engineering Manager,sometime")]
    [InlineData("Jane,Doe")]
    public void Given_RowWithoutAProfileOrADay_When_TryRead_Then_CountsItAsUnreadable(string row)
    {
        var content = Export(row, "Sam,Roe,https://www.linkedin.com/in/sam-roe,,Wise,Staff Engineer,05 Mar 2019");

        var report = _export.TryRead(content);

        report.ShouldNotBeNull();
        report.Connections.ShouldHaveSingleItem().Profile.ShouldBe(Key("sam-roe"));
        report.UnreadableRows.ShouldBe(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("just some text")]
    [InlineData("Name,Company\nJane,Monzo")]
    [InlineData("First Name,Last Name,URL\nJane,Doe,https://www.linkedin.com/in/jane")]
    public void Given_TextThatIsNotTheExport_When_TryRead_Then_ReturnsNull(string content) =>
        _export.TryRead(content).ShouldBeNull();

    #region Initialization

    private const string Header = "First Name,Last Name,URL,Email Address,Company,Position,Connected On";

    private readonly LinkedInConnectionsExport _export = new(new ProfileKeyResolver([new LinkedInProfileIdentifier()]));

    #endregion

    #region Helpers

    private static string Export(params string[] rows) => string.Join('\n', [Header, .. rows]);

    private static ProfileKey Key(string slug) => ProfileKey.Create(PlatformId.From("linkedin"), slug);

    #endregion
}
