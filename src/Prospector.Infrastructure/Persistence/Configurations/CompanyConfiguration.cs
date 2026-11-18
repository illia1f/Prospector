using Prospector.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        // NOCASE makes "Monzo" and "monzo" the same company, in the unique index and in lookups.
        builder.Property(c => c.Name).IsRequired().UseCollation("NOCASE");
        builder.HasIndex(c => c.Name).IsUnique();
    }
}
