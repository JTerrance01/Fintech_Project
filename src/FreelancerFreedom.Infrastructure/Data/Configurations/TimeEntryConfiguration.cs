using FreelancerFreedom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerFreedom.Infrastructure.Data.Configurations;

public class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.HourlyRate)
            .HasPrecision(18, 2);

        // Ignore calculated properties
        builder.Ignore(x => x.Duration);
        builder.Ignore(x => x.TotalHours);
        builder.Ignore(x => x.TotalAmount);

        builder.HasOne(x => x.Client)
            .WithMany(x => x.TimeEntries)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => new { x.TenantId, x.IsBilled });
        builder.HasIndex(x => new { x.TenantId, x.ClientId });
    }
}
