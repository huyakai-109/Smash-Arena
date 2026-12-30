namespace SmashArena.Common.Helpers
{
    // Display label for a person: the display name, or the user name when it is blank.
    public static class PersonNameHelper
    {
        public static string Label(string? displayName, string userName)
        {
            return string.IsNullOrWhiteSpace(displayName) ? userName : displayName;
        }
    }
}
