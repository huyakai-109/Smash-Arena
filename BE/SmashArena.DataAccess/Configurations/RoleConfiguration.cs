using SmashArena.Common.Constants;
using SmashArena.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SmashArena.DataAccess.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        private static readonly DateTimeOffset SeedDate = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.HasKey(role => role.Id).HasName("RoleId");
            builder.HasIndex(role => role.NormalizedName).HasDatabaseName("RoleNameIndex").IsUnique();
            builder.Property(role => role.ConcurrencyStamp).IsConcurrencyToken();
            builder.Property(role => role.Name).HasMaxLength(256);
            builder.Property(role => role.NormalizedName).HasMaxLength(256);

            // Seeded from RolePolicies.Roles. ConcurrencyStamp must be a constant,
            // or every migration would rewrite the rows.
            builder.HasData(RolePolicies.Roles.Select(r => new Role
            {
                Id = r.Id,
                Name = r.Name,
                NormalizedName = r.Name.ToUpperInvariant(),
                DisplayName = r.DisplayName,
                ConcurrencyStamp = $"role-{r.Id}",
                CreatedAt = SeedDate,
                UpdatedAt = SeedDate,
            }));
        }
    }
}
