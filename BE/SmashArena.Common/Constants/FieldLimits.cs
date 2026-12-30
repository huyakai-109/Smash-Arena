namespace SmashArena.Common.Constants
{
    // Column lengths shared by the request models ([MaxLength]) and the EF
    // configurations, so UI <= API <= database always agree.
    public static class FieldLimits
    {
        public const int FileNameMaxLength = 255;

        public struct User
        {
            public const int UserNameMaxLength = 256;
            public const int EmailMaxLength = 256;
            public const int DisplayNameMaxLength = 100;
            public const int PasswordMaxLength = 128;
        }

        public struct Example
        {
            public const int NameMaxLength = 200;
            public const int DescriptionMaxLength = 2000;
        }
    }
}
