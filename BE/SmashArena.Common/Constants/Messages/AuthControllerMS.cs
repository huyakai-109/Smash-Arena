namespace SmashArena.Common.Constants.Messages
{
    // Error codes returned in ExecutionRes.ErrorCode; the client branches on these.
    public static class AuthControllerMS
    {
        public struct Login
        {
            public const string InvalidCredential = "Auth.Login.InvalidCredential";
            public const string WillBeLockedOut = "Auth.Login.WillBeLockedOut";
            public const string LockedOut = "Auth.Login.LockedOut";

            // Correct password, but MustChangePassword is set: no tokens until
            // POST auth/password/change-required succeeds.
            public const string PasswordChangeRequired = "Auth.Login.PasswordChangeRequired";
            public const string Exception = "Auth.Login.Exception";
        }

        public struct Refresh
        {
            public const string InvalidToken = "Auth.Refresh.InvalidToken";
            public const string Exception = "Auth.Refresh.Exception";
        }

        public struct Logout
        {
            public const string Exception = "Auth.Logout.Exception";
        }

        public struct ChangeRequired
        {
            public const string InvalidCredential = "Auth.ChangeRequired.InvalidCredential";
            public const string PolicyViolation = "Auth.ChangeRequired.PolicyViolation";
            public const string Exception = "Auth.ChangeRequired.Exception";
        }
    }
}
