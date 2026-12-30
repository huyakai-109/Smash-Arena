namespace SmashArena.Common.Constants
{
    public static class ConfigKeys
    {
        public const string EnableSwagger = "EnableSwagger";
        public const string AutoMigration = "AutoMigration";
        public const string AutoMapperLicense = "LuckyPennyLicense";

        public struct App
        {
            // IANA/Windows zone id used to turn UTC instants into local calendar dates.
            public const string TimeZone = "App:TimeZone";
        }

        public struct Databases
        {
            public const string MainDb = "ConnectionStrings:MyDatabase";
            public const string Redis = "ConnectionStrings:RedisDatabase";
            public const string Quartz = "ConnectionStrings:QuartzDatabase";
        }

        public struct Security
        {
            public struct Lockout
            {
                public const string MaxFailedAccessAttempts = "Security:Lockout:MaxFailedAccessAttempts";
                public const string DefaultLockoutMinutes = "Security:Lockout:DefaultLockoutMinutes";
            }

            public struct Jwt
            {
                public const string Secret = "Security:Jwt:Secret";
                public const string RefreshSecret = "Security:Jwt:RefreshSecret";
                public const string ExpirationMinutes = "Security:Jwt:ExpirationMinutes";
                public const string RefreshExpirationDays = "Security:Jwt:RefreshExpirationDays";
                public const string Issuer = "Security:Jwt:Issuer";
                public const string Audience = "Security:Jwt:Audience";
            }

            public struct Password
            {
                public const string RequiredLength = "Security:Password:RequiredLength";
            }
        }

        public struct Cors
        {
            public const string AllowedOrigins = "Cors:AllowedOrigins";
        }

        // First administrator, created at startup when the database has no user yet.
        public struct Seed
        {
            public const string AdminUserName = "Seed:Admin:UserName";
            public const string AdminPassword = "Seed:Admin:Password";
        }

        public struct MinIO
        {
            public const string Endpoint = "MinIO:Endpoint";
            public const string AccessKey = "MinIO:AccessKey";
            public const string SecretKey = "MinIO:SecretKey";
            public const string Secure = "MinIO:Secure";
            public const string Region = "MinIO:Region";

            // Anonymous-read bucket for public files.
            public const string Bucket = "MinIO:Bucket";

            // No anonymous policy: files served only through the API (avatars, private documents).
            public const string PrivateBucket = "MinIO:PrivateBucket";
        }

        public struct Email
        {
            public const string Host = "Email:Host";
            public const string Port = "Email:Port";
            public const string UseSsl = "Email:UseSsl";
            public const string UserName = "Email:UserName";
            public const string Password = "Email:Password";
            public const string FromAddress = "Email:FromAddress";
            public const string FromName = "Email:FromName";
        }

        public struct Quartz
        {
            public const string ExampleJobCron = "Quartz:Jobs:ExampleJob:Cron";
        }
    }
}
