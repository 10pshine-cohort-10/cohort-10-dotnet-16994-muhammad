using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;

namespace TaskManagement.Api.Realtime;

[Authorize]
public sealed class TasksHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userIdValue = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        if (Guid.TryParse(userIdValue, out var userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, TaskRealtimeGroups.ForUser(userId));
        }

        if (Context.User?.IsInRole(RoleNames.Admin) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, TaskRealtimeGroups.Admins);
        }

        await base.OnConnectedAsync();
    }
}
