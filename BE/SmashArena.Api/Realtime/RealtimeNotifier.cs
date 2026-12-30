using SmashArena.BusinessLogic.Ports;
using Microsoft.AspNetCore.SignalR;

namespace SmashArena.Api.Realtime
{
    public class RealtimeNotifier(IHubContext<NotificationHub> hubContext) : IRealtimeNotifier
    {
        public Task SendToUser(long userId, string method, object payload, CancellationToken cancellationToken = default) =>
            hubContext.Clients.Group(NotificationHub.UserGroup(userId)).SendAsync(method, payload, cancellationToken);

        public Task SendToAll(string method, object payload, CancellationToken cancellationToken = default) =>
            hubContext.Clients.All.SendAsync(method, payload, cancellationToken);
    }
}
