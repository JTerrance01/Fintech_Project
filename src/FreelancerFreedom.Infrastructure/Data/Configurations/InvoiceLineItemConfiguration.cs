using FreelancerFreedom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerFreedom.Infrastructure.Data.Configurations;

public class InvoiceLineItemConfiguration : IEntityTypeConfiguration<InvoiceLineItem>
{
    public void Configure(EntityTypeBuilder<InvoiceLineItem> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.Quantity)
            .HasPrecision(10, 2);

        builder.Property(x => x.Rate)
            .HasPrecision(18, 2);

        // Ignore calculated property
        builder.Ignore(x => x.Total);

        builder.HasOne(x => x.Invoice)
            .WithMany(x => x.LineItems)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TimeEntry)
            .WithMany()
            .HasForeignKey(x => x.TimeEntryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
