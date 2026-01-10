using FreelancerFreedom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerFreedom.Infrastructure.Data.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.PublicGuid)
            .IsRequired();

        builder.Property(x => x.TaxRate)
            .HasPrecision(5, 4);

        builder.Property(x => x.Notes)
            .HasMaxLength(2000);

        // Ignore calculated properties
        builder.Ignore(x => x.Subtotal);
        builder.Ignore(x => x.TaxAmount);
        builder.Ignore(x => x.Total);

        builder.HasOne(x => x.Client)
            .WithMany(x => x.Invoices)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Payment)
            .WithOne(x => x.Invoice)
            .HasForeignKey<Payment>(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => x.PublicGuid).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique();
    }
}
