namespace Wane.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wane.Domain.Entities;

/// <summary>
/// Maps <see cref="RefreshToken"/> to the <c>refresh_tokens</c> table.
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    /// <summary>
    /// Sets the table, the key, a unique index on the token hash and the column rules
    /// (required hash of exactly the length of a SHA-256 hash in hexadecimal, required creation and expiry times).
    /// The revocation time stays optional, since it is empty until the token is revoked.
    /// </summary>
    /// <param name="builder">The builder of the entity.</param>
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Version).IsRowVersion();
        builder.HasIndex(p => p.TokenHash).IsUnique();
        builder.Property(p => p.TokenHash).IsRequired().HasMaxLength(RefreshToken.HashLength);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.ExpiresAt).IsRequired();
    }
}
