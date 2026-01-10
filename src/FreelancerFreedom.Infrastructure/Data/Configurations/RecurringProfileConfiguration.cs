using FreelancerFreedom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerFreedom.Infrastructure.Data.Configurations;

public class RecurringProfileConfiguration : IEntityTypeConfiguration<RecurringProfile>
{
    public void Configure(EntityTypeBuilder<RecurringProfile> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Property(x => x.LastRunError)
            .HasMaxLength(2000);

        // Ignore calculated property
        builder.Ignore(x => x.MonthlyAmount);

        builder.HasOne(x => x.Client)
            .WithMany(x => x.RecurringProfiles)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => x.NextRunDate);
        builder.HasIndex(x => new { x.TenantId, x.Status });
    }
}
