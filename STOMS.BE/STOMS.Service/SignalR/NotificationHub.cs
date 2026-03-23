using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace STOMS.Service.SignalR;

/// <summary>Kết nối JWT; tự thêm connection vào group member_{memberId} để nhận thông báo realtime.</summary>
[Authorize]
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var memberClaim = Context.User?.FindFirst("memberId");
        if (memberClaim != null && long.TryParse(memberClaim.Value, out var memberId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"member_{memberId}");

        await base.OnConnectedAsync();
    }
}

