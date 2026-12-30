namespace SmashArena.Common.Constants
{
    public static class CacheConstants
    {
        // Prefix of every Redis key, so several apps can share one Redis.
        public const string InstanceName = "SmashArena:";

        public struct Durations
        {
            public static readonly TimeSpan Short = TimeSpan.FromMinutes(5);
            public static readonly TimeSpan OneHour = TimeSpan.FromHours(1);
            public static readonly TimeSpan OneDay = TimeSpan.FromDays(1);
        }

        // One key builder per cached thing, so a key is never a scattered literal.
        public struct Keys
        {
            public static string Example(long id) => $"example:{id}";
        }
    }
}
