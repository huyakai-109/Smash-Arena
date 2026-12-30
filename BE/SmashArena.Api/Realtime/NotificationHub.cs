using SmashArena.Common.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SmashArena.Api.Realtime
{
    // Server-to-client only: clients listen, they do not call hub methods.
    [Authorize]
    public class NotificationHub(ILogger<NotificationHub> logger) : Hub
    {
        public static string UserGroup(long userId) => $"user:{userId}";

        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.Claims.GetUserIdNullable();
            if (userId == null)
            {
                Context.Abort();
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId.Value));
            logger.LogDebug("User {UserId} connected to notifications", userId);
            await base.OnConnectedAsync();
        }
    }
}
