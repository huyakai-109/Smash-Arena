namespace SmashArena.BusinessLogic.Ports
{
    // Pushes a message to connected clients over SignalR. Implemented in the API
    // (Realtime/RealtimeNotifier) so services never depend on the hub.
    public interface IRealtimeNotifier
    {
        Task SendToUser(long userId, string method, object payload, CancellationToken cancellationToken = default);

        Task SendToAll(string method, object payload, CancellationToken cancellationToken = default);
    }

    // Client method names, shared by the server and the React client.
    public static class RealtimeMethods
    {
        public const string Notification = "notification";

        // The account was deactivated or its password reset: the client signs out.
        public const string ForceLogout = "forceLogout";
    }
}
