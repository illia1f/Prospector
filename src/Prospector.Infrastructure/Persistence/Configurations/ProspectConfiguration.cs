using Prospector.Domain.Jobs;
using Prospector.Domain.Prospects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence.Configurations;

internal sealed class ProspectConfiguration : IEntityTypeConfiguration<Prospect>
{
    public void Configure(EntityTypeBuilder<Prospect> builder)
    {
        builder.Property(p => p.Key).IsRequired();
        builder.Property(p => p.Name).IsRequired();
        builder.Property(p => p.Source).IsRequired();

        // The agent scores a prospect while I may be deciding on it in the viewer.
        builder.HasRowVersion();

        // One prospect per profile, ever: rejected ones stay, so searches never resurface them.
        builder.HasIndex(p => p.Key).IsUnique();
        builder.HasIndex(p => p.Status);

        builder.HasOne(p => p.Person).WithMany().HasForeignKey(p => p.PersonId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Job>().WithMany().HasForeignKey(p => p.TargetJobId).OnDelete(DeleteBehavior.SetNull);
    }
}
