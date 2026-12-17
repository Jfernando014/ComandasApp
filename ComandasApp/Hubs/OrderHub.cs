using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace ComandasApp.Hubs
{
    public class OrderHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var role = Context.User?.FindFirstValue(ClaimTypes.Role);
            if (!string.IsNullOrWhiteSpace(role))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"Role:{role}");
            }

            await base.OnConnectedAsync();
        }

        public async Task JoinRoleGroup(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return;

            await Groups.AddToGroupAsync(Context.ConnectionId, $"Role:{role.Trim()}");
        }
    }
}
