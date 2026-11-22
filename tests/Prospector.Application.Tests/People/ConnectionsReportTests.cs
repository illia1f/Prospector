using Prospector.Application.People;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Tests.People;

public sealed class ConnectionsReportTests
{
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(2, 3, true)]
    [InlineData(0, 3, false)]
    public void Given_ReadAndUnreadableRows_When_IsReadable_Then_IsTrueUnlessEveryRowWasLeftOut(int read, int unreadable, bool expected)
    {
        var report = new ConnectionsReport([.. Enumerable.Range(1, read).Select(Connection)], unreadable);

        report.IsReadable.ShouldBe(expected);
    }

    #region Helpers

    private static ReportedConnection Connection(int n) => new(
        ProfileKey.Create(PlatformId.From("linkedin"), $"member-{n}"),
        new DateOnly(2026, 11, 20),
        Name: null,
        Title: null,
        Company: null,
        ProfileUrl: null);

    #endregion
}
