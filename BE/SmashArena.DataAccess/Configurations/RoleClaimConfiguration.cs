using SmashArena.Common.Constants;
using SmashArena.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SmashArena.DataAccess.Configurations
{
    public class RoleClaimConfiguration : IEntityTypeConfiguration<RoleClaim>
    {
        private static readonly DateTimeOffset SeedDate = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public void Configure(EntityTypeBuilder<RoleClaim> builder)
        {
            builder.HasKey(roleClaim => roleClaim.Id).HasName("RoleClaimId");

            builder
                .HasOne(roleClaim => roleClaim.Role)
                .WithMany(role => role.RoleClaims)
                .HasForeignKey(roleClaim => roleClaim.RoleId);

            // Each row's id is fixed in RolePolicies.<Role>.SeededClaims, so removing a
            // permission deletes only its own row and never renumbers another.
            SeedRole(builder, RolePolicies.Admin.Id, RolePolicies.Admin.SeededClaims);
            SeedRole(builder, RolePolicies.User.Id, RolePolicies.User.SeededClaims);
        }

        private static void SeedRole(EntityTypeBuilder<RoleClaim> builder, long roleId, (int Id, string Permission)[] claims)
        {
            builder.HasData(claims.Select(c => new RoleClaim
            {
                Id = c.Id,
                RoleId = roleId,
                ClaimType = RolePolicies.ClaimType,
                ClaimValue = c.Permission,
                CreatedAt = SeedDate,
                UpdatedAt = SeedDate,
            }));
        }
    }
}
