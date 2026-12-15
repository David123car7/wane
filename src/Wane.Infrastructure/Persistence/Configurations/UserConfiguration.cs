namespace Wane.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wane.Domain.Entities;

/// <summary>
/// Maps <see cref="User"/> to the <c>users</c> table.
/// </summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>
    /// Sets the table, the key, a unique index on the username and the column rules
    /// (required username of up to 100 characters, required password hash of up to 256).
    /// It also adds a hidden <c>SingleLogin</c> column with a unique index, so the table can hold only one user.
    /// </summary>
    /// <param name="builder">The builder of the entity.</param>
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => p.Username).IsUnique();
        builder.Property(p => p.Username).IsRequired().HasMaxLength(User.UsernameMaxLength);
        builder.Property(p => p.Password).IsRequired().HasMaxLength(User.PasswordHashMaxLength);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt);

        // An instance has a single login. This hidden column is not a property of User: the database
        // fills it with the same default in every row, and the unique index then rejects a second row.
        // An integer is used instead of a bool, because EF Core warns about a bool with a default of true.
        builder.Property<int>("SingleLogin").HasDefaultValue(1);
        builder.HasIndex("SingleLogin").IsUnique();
    }
}
