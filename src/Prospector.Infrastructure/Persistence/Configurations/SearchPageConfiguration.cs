using Prospector.Domain.Searches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence.Configurations;

internal sealed class SearchPageConfiguration : IEntityTypeConfiguration<SearchPage>
{
    public void Configure(EntityTypeBuilder<SearchPage> builder)
    {
        builder.ToTable("SearchPages");

        // The key doubles as the concurrency guard: a second session saving the same page number fails.
        builder.HasKey(p => new { p.SearchId, p.PageNo });

        builder.Ignore(p => p.HasMore);
        builder.Ignore(p => p.NewRate);
    }
}
