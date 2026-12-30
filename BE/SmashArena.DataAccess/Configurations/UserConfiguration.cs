using SmashArena.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SmashArena.DataAccess.Configurations
{
    // No user is seeded here: the first administrator is created at startup from
    // Seed:Admin settings (AdminSeedConfiguration), so no password hash is committed.
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.HasKey(user => user.Id).HasName("UserId");
            builder.HasIndex(user => user.NormalizedUserName).HasDatabaseName("UserNameIndex").IsUnique();
            builder.HasIndex(user => user.NormalizedEmail).HasDatabaseName("EmailIndex");
            builder.Property(user => user.ConcurrencyStamp).IsConcurrencyToken();
            builder.Property(user => user.UserName).HasMaxLength(256);
            builder.Property(user => user.NormalizedUserName).HasMaxLength(256);
            builder.Property(user => user.Email).HasMaxLength(256);
            builder.Property(user => user.NormalizedEmail).HasMaxLength(256);
            builder.Property(user => user.DisplayName).HasMaxLength(100);
            builder.Property(user => user.AvatarObjectKey).HasMaxLength(200);

            builder.HasQueryFilter(user => !user.IsDeleted);
        }
    }
}
