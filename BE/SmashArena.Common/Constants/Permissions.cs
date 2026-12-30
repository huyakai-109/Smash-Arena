namespace SmashArena.Common.Constants
{
    // A permission is a string carried in the access token as a RolePolicy claim.
    // To add one: the constant here, the All list, the role lists in RolePolicies,
    // then a migration (RoleClaimConfiguration seeds the rows from RolePolicies).
    public static class Permissions
    {
        public static readonly string[] All =
        [
            Users.ViewUsers,
            Users.ManageUsers,
            Examples.ViewExamples,
            Examples.ManageExamples,
        ];

        public struct Users
        {
            public const string ViewUsers = "ViewUsers";

            // Create, change role, deactivate/activate, reset password, unlock, remove avatar.
            public const string ManageUsers = "ManageUsers";
        }

        public struct Examples
        {
            public const string ViewExamples = "ViewExamples";

            // Create, update, delete.
            public const string ManageExamples = "ManageExamples";
        }
    }
}
