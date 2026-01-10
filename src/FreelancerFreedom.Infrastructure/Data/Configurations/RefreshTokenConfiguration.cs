using FreelancerFreedom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerFreedom.Infrastructure.Data.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Token)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ExpiresAt)
            .IsRequired();

        builder.Property(x => x.ReplacedByToken)
            .HasMaxLength(256);

        // Index for quick lookup by token
        builder.HasIndex(x => x.Token)
            .IsUnique();

        // Index for finding user's tokens
        builder.HasIndex(x => x.UserId);

        // Index for cleanup of expired tokens
        builder.HasIndex(x => x.ExpiresAt);
    }
}
