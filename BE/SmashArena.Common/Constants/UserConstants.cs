namespace SmashArena.Common.Constants
{
    public class UserConstants
    {
        public const long AdminId = 1;

        public static class Password
        {
            // Length of the server-generated temporary password (create user, reset password).
            public const int TemporaryLength = 16;
        }

        public static class Claim
        {
            public const string Name = "Name";
            public const string JobTitle = "JobTitle";
            public const string AvatarUrl = "AvatarUrl";
        }
    }
}
