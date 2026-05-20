using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevOpsMonitor.Api.Hubs;

// All real-time events flow through here. Admins join the "admins" group
// and receive every activity from every developer. Developers join their
// own group (named after their user-id) and only receive events the server
// chooses to send back to them.
[Authorize]
public class ActivityHub : Hub
{
    public const string AdminsGroup = "admins";

    public override async Task OnConnectedAsync()
    {
        var role = Context.User?.FindFirst("role")?.Value ?? "developer";
        var userId = Context.User?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;

        if (role == "admin")
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);
        }
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var role = Context.User?.FindFirst("role")?.Value ?? "developer";
        var userId = Context.User?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;

        if (role == "admin")
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, AdminsGroup);
        }
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user:{userId}");
        }
        await base.OnDisconnectedAsync(exception);
    }
}
