using Prospector.Application.Companies;
using Prospector.Application.JobApplications;
using Prospector.Application.People;
using Prospector.Application.Platforms;
using Prospector.Application.Platforms.LinkedIn;
using Prospector.Application.Prospects;
using Prospector.Application.Searches;
using Microsoft.Extensions.DependencyInjection;

namespace Prospector.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers every use case. Ports are registered by Infrastructure.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CompanyDirectory>();

        // One line per platform whose profile URLs identify people.
        services.AddSingleton<IProfileIdentifier, LinkedInProfileIdentifier>();
        services.AddSingleton<ProfileKeyResolver>();

        // One line per platform that can export a list of my connections.
        services.AddSingleton<LinkedInConnectionsExport>();

        services.AddScoped<GetSearchState>();
        services.AddScoped<CommitSearchPage>();

        services.AddScoped<ListProspects>();
        services.AddScoped<GetTriageQueue>();
        services.AddScoped<EvaluateProspect>();
        services.AddScoped<AcceptProspect>();
        services.AddScoped<RejectProspect>();
        services.AddScoped<SnoozeProspect>();

        services.AddScoped<FindPeople>();
        services.AddScoped<BrowsePeople>();
        services.AddScoped<ChangeOutreachStatus>();
        services.AddScoped<FindNewConnections>();
        services.AddScoped<ConfirmConnections>();

        services.AddScoped<ListJobApplications>();
        services.AddScoped<TrackJob>();
        services.AddScoped<ChangeJobApplicationStatus>();

        return services;
    }
}
