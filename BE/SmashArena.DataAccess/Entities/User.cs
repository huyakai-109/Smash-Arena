using System.ComponentModel.DataAnnotations.Schema;
using SmashArena.DataAccess.IEntities;
using Microsoft.AspNetCore.Identity;

namespace SmashArena.DataAccess.Entities
{
    [Table("Users")]
    public class User : IdentityUser<long>, IBaseEntity, IIsDeletedEntity
    {
        public bool IsDeleted { get; set; }

        // Shown instead of UserName when set.
        public string DisplayName { get; set; }

        // Private-bucket MinIO key; clients get /api/v1/users/{id}/avatar, never the key.
        public string AvatarObjectKey { get; set; }

        // Null = active. Different from IsDeleted (soft delete) and from Identity
        // lockout (too many failed logins).
        public DateTimeOffset? DeactivatedAt { get; set; }

        // Set on a server-generated password: login is refused until it is changed.
        public bool MustChangePassword { get; set; }

        public virtual ICollection<UserClaim> UserClaims { get; set; }

        public virtual ICollection<UserLogin> UserLogins { get; set; }

        public virtual ICollection<UserToken> UserTokens { get; set; }

        public virtual ICollection<UserRole> UserRoles { get; set; }

        public long CreatedBy { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public long UpdatedBy { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
    }
}
