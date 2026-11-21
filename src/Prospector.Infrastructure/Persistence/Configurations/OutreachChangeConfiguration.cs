using Prospector.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence.Configurations;

internal sealed class OutreachChangeConfiguration : IEntityTypeConfiguration<OutreachChange>
{
    public void Configure(EntityTypeBuilder<OutreachChange> builder) => builder.ToTable("OutreachChanges");
}
