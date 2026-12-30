namespace SmashArena.Common.Helpers
{
    // The object key never contains the uploaded filename (no path traversal, no
    // leaked name): it is server-generated, and its stem doubles as the
    // cache-busting "v" query value of the avatar URL.
    public static class AvatarKeyHelper
    {
        public static string BuildKey(long userId, Guid id, string extension) => $"avatars/{userId}/{id:N}.{extension}";

        public static string? ExtractVersion(string? objectKey) =>
            string.IsNullOrEmpty(objectKey) ? null : System.IO.Path.GetFileNameWithoutExtension(objectKey);

        public static string? BuildUrl(long userId, string? objectKey)
        {
            var version = ExtractVersion(objectKey);
            return version == null ? null : $"/api/v1/users/{userId}/avatar?v={version}";
        }
    }
}
