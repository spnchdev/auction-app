using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace NotificationService.Hubs;

/// <summary>
/// SignalR hub broadcasting real-time lot updates and authenticated user outbid/invoice notifications.
/// </summary>
public sealed class AuctionHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!string.IsNullOrWhiteSpace(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");
        }

        await base.OnConnectedAsync();
    }

    public Task JoinLotGroup(string lotId)
        => Groups.AddToGroupAsync(Context.ConnectionId, $"lot:{lotId}");

    public Task LeaveLotGroup(string lotId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"lot:{lotId}");
}
