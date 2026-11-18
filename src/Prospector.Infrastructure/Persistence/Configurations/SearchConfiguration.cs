using Prospector.Domain.Searches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence.Configurations;

internal sealed class SearchConfiguration : IEntityTypeConfiguration<Search>
{
    public void Configure(EntityTypeBuilder<Search> builder)
    {
        builder.Property(s => s.Source).IsRequired();
        builder.Property(s => s.FiltersJson).IsRequired();
        builder.Property(s => s.FiltersHash).IsRequired();

        // Two sessions starting the same slice: the second insert fails and becomes a ConflictException.
        builder.HasIndex(s => new { s.Source, s.FiltersHash }).IsUnique();

        builder.HasMany(s => s.Pages).WithOne().HasForeignKey(p => p.SearchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(s => s.Hits).WithOne().HasForeignKey(h => h.SearchId).OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(s => s.LastPage);
        builder.Ignore(s => s.NextPageNo);
    }
}
