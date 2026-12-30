namespace SmashArena.BusinessLogic.Dtos.Users
{
    public class UserAdminResDto
    {
        public long Id { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? DisplayName { get; set; }

        public string Role { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTimeOffset? DeactivatedAt { get; set; }

        public bool MustChangePassword { get; set; }

        public bool IsLockedOut { get; set; }

        // End of the current lockout (UTC); null when not locked out.
        public DateTimeOffset? LockoutEnd { get; set; }

        public int AccessFailedCount { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public string? AvatarUrl { get; set; }
    }

    public class UserCreatedResDto
    {
        public UserAdminResDto User { get; set; } = null!;

        // Shown once to the administrator; never stored in clear or logged.
        public string TemporaryPassword { get; set; } = string.Empty;
    }

    public class UserCreateReqDto
    {
        public string UserName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? DisplayName { get; set; }

        public string Role { get; set; } = string.Empty;
    }

    public class UserSearchDto : SmashArena.BusinessLogic.Dtos.Base.SearchDto
    {
        public bool? IsActive { get; set; }
    }
}
