using FreelancerFreedom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerFreedom.Infrastructure.Data.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.StripePaymentIntentId)
            .HasMaxLength(255);

        builder.Property(x => x.StripeChargeId)
            .HasMaxLength(255);

        builder.Property(x => x.GrossAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.StripeFee)
            .HasPrecision(18, 2);

        builder.Property(x => x.ReceiptUrl)
            .HasMaxLength(500);

        // Ignore calculated property
        builder.Ignore(x => x.NetAmount);

        builder.HasIndex(x => x.StripePaymentIntentId);
    }
}
