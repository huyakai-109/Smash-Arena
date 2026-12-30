namespace SmashArena.BusinessLogic.Dtos.Auth
{
    public class LoginResultDto
    {
        public string? Token { get; set; }

        public string? RefreshToken { get; set; }

        public DateTimeOffset RefreshTokenExpiresAt { get; set; }

        public string[] Permissions { get; set; } = [];

        public bool Success { get; set; }

        public bool InvalidCredential { get; set; }

        public bool WillBeLockedOut { get; set; }

        public bool IsLockedOut { get; set; }

        // Correct password, but the account must change it first: no tokens are issued.
        public bool PasswordChangeRequired { get; set; }
    }
}
