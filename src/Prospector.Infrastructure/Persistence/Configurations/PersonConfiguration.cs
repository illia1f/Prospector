using Prospector.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence.Configurations;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        // Two viewer tabs can show the same person with different outreach statuses.
        builder.HasRowVersion();

        builder.Property(p => p.Name).IsRequired();
        builder.HasIndex(p => p.Name);
        builder.HasIndex(p => p.Outreach);
        builder.Ignore(p => p.OutreachChangedAt);

        builder.HasOne(p => p.Company).WithMany().HasForeignKey(p => p.CompanyId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(p => p.Profiles).WithOne().HasForeignKey(p => p.PersonId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.OutreachHistory).WithOne().HasForeignKey(c => c.PersonId).OnDelete(DeleteBehavior.Cascade);
    }
}
