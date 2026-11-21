using Prospector.Application.Common;
using Prospector.Domain.Companies;
using Prospector.Domain.JobApplications;
using Prospector.Domain.Jobs;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;
using Prospector.Infrastructure.Persistence;
using Prospector.Infrastructure.Persistence.Repositories;

namespace Prospector.Infrastructure.Tests.Persistence;

public sealed class ConcurrencyTests
{
    [Fact]
    public async Task Given_ProspectDecidedInAnotherSession_When_SaveChangesAsync_Then_SecondGetsConflict()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var id = await SaveProspectAsync(database);
        // Both sessions load the prospect while it is New: the agent to score it, the viewer to reject it.
        await using var agent = database.CreateContext();
        await using var viewer = database.CreateContext();
        var scored = await new ProspectRepository(agent).FindAsync(id, CancellationToken.None);
        var rejected = await new ProspectRepository(viewer).FindAsync(id, CancellationToken.None);
        rejected!.Reject(RejectScope.Person, note: null, Now);
        await new UnitOfWork(viewer).SaveChangesAsync(CancellationToken.None);

        scored!.Evaluate(8, "strong match");

        await Should.ThrowAsync<ConflictException>(() => new UnitOfWork(agent).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Given_ApplicationMovedInAnotherSession_When_SaveChangesAsync_Then_SecondGetsConflict()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var id = await SaveApplicationAsync(database);
        await using var tabA = database.CreateContext();
        await using var tabB = database.CreateContext();
        var inTabA = await new JobApplicationRepository(tabA).FindAsync(id, CancellationToken.None);
        var inTabB = await new JobApplicationRepository(tabB).FindAsync(id, CancellationToken.None);
        inTabA!.MoveTo(JobApplicationStatus.Withdrawn, Now);
        await new UnitOfWork(tabA).SaveChangesAsync(CancellationToken.None);

        inTabB!.MoveTo(JobApplicationStatus.Applied, Now);

        await Should.ThrowAsync<ConflictException>(() => new UnitOfWork(tabB).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Given_OutreachChangedInAnotherSession_When_SaveChangesAsync_Then_SecondGetsConflict()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var id = await SavePersonAsync(database);
        await using var tabA = database.CreateContext();
        await using var tabB = database.CreateContext();
        var inTabA = await new PersonRepository(tabA).FindAsync(id, CancellationToken.None);
        var inTabB = await new PersonRepository(tabB).FindAsync(id, CancellationToken.None);
        inTabA!.ChangeOutreach(OutreachStatus.RequestSent, Now);
        await new UnitOfWork(tabA).SaveChangesAsync(CancellationToken.None);

        inTabB!.ChangeOutreach(OutreachStatus.Messaged, Now);

        await Should.ThrowAsync<ConflictException>(() => new UnitOfWork(tabB).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Given_ProspectChangedTwiceInOneSession_When_SaveChangesAsync_Then_BothSavesSucceed()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var id = await SaveProspectAsync(database);
        await using var context = database.CreateContext();
        var prospect = await new ProspectRepository(context).FindAsync(id, CancellationToken.None);
        prospect!.Evaluate(5, "first pass");
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken.None);

        prospect.Evaluate(8, "second pass");
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken.None);

        await using var readContext = database.CreateContext();
        readContext.Prospects.ShouldHaveSingleItem().Score.ShouldBe(8);
    }

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly PlatformId Clay = PlatformId.From("clay");

    #endregion

    #region Helpers

    private static async Task<int> SaveProspectAsync(SqliteDatabase database)
    {
        await using var context = database.CreateContext();
        var prospect = Prospect.Discover(
            ProfileKey.Create(Clay, "c-1"), new ProspectProfile("Jane", null, null, null, null, "c-1"), Clay, null, Now);
        context.Prospects.Add(prospect);
        await context.SaveChangesAsync();
        return prospect.Id;
    }

    private static async Task<int> SaveApplicationAsync(SqliteDatabase database)
    {
        await using var context = database.CreateContext();
        var application = JobApplication.Create(Job.Create(Company.Create("Monzo", Now), "Engineering Manager", null, null, Now), Now);
        context.JobApplications.Add(application);
        await context.SaveChangesAsync();
        return application.Id;
    }

    private static async Task<int> SavePersonAsync(SqliteDatabase database)
    {
        await using var context = database.CreateContext();
        var person = Person.Create("Jane", title: null, company: null, location: null, Now);
        context.People.Add(person);
        await context.SaveChangesAsync();
        return person.Id;
    }

    #endregion
}
