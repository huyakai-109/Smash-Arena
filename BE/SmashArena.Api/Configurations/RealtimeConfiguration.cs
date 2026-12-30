using System.Text.Json;
using System.Text.Json.Serialization;
using SmashArena.Api.Realtime;

namespace SmashArena.Api.Configurations
{
    // SignalR: one authorized hub; each connection joins its user's group, so a
    // service can reach a user on every tab and device (IRealtimeNotifier).
    // Several API instances need a backplane (Redis: AddStackExchangeRedis).
    public static class RealtimeConfiguration
    {
        public const string HubPath = "/hubs/notifications";

        public static void AddRealtime(this IServiceCollection collection)
        {
            collection.AddSignalR(options =>
            {
                options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
                options.MaximumReceiveMessageSize = 32 * 1024;
            }).AddJsonProtocol(options =>
            {
                options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });
        }

        public static void UseRealtime(this WebApplication app)
        {
            // Closes the connection when the access token expires; the client
            // reconnects with a fresh token from its accessTokenFactory.
            app.MapHub<NotificationHub>(HubPath, options => options.CloseOnAuthenticationExpiration = true);
        }
    }
}
