namespace SmashArena.Common.Constants
{
    // Seeded roles and the permissions each one holds. Claim ids are fixed:
    // append new rows with a new id, never renumber or reuse a removed one.
    public static class RolePolicies
    {
        public const string ClaimType = "RolePolicy";

        public static class Admin
        {
            public const long Id = 1;
            public const string Name = "Admin";
            public const string DisplayName = "Administrator";

            public static readonly (int Id, string Permission)[] SeededClaims =
            [
                (1, Permissions.Users.ViewUsers),
                (2, Permissions.Users.ManageUsers),
                (3, Permissions.Examples.ViewExamples),
                (4, Permissions.Examples.ManageExamples),
            ];

            public static readonly string[] AllowedPermissions = [.. SeededClaims.Select(c => c.Permission)];
        }

        public static class User
        {
            public const long Id = 2;
            public const string Name = "User";
            public const string DisplayName = "User";

            public static readonly (int Id, string Permission)[] SeededClaims =
            [
                (1001, Permissions.Examples.ViewExamples),
            ];

            public static readonly string[] AllowedPermissions = [.. SeededClaims.Select(c => c.Permission)];
        }

        public static readonly (long Id, string Name, string DisplayName)[] Roles =
        [
            (Admin.Id, Admin.Name, Admin.DisplayName),
            (User.Id, User.Name, User.DisplayName),
        ];
    }
}
