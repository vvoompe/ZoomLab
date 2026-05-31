using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using ZoomLab.Web.Services;
using ZoomLab.Web.ViewModels;

namespace ZoomLab.Web.Hubs;

[Authorize]
public class ChatHub(ChatService chatService) : Hub
{
    public async Task JoinRoom(int roomId)
    {
        var userId = GetUserId();
        var room = await chatService.GetRoomAsync(roomId, userId);
        if (room == null) return;

        await Groups.AddToGroupAsync(Context.ConnectionId, $"room_{roomId}");
    }

    public async Task LeaveRoom(int roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"room_{roomId}");
    }

    public async Task SendMessage(int roomId, string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return;

        var userId = GetUserId();
        var msg = await chatService.SaveMessageAsync(roomId, userId, content.Trim());

        var vm = new MessageViewModel
        {
            Id = msg.Id,
            Content = msg.Content,
            SenderId = msg.SenderId,
            SenderName = msg.Sender.DisplayName,
            SentAt = msg.SentAt,
            Type = msg.Type
        };

        await Clients.Group($"room_{roomId}").SendAsync("ReceiveMessage", vm);
    }

    public async Task NotifyTyping(int roomId)
    {
        var userId = GetUserId();
        var user = await chatService.GetAllUsersExceptAsync(-1);
        var sender = user.FirstOrDefault(u => u.Id == userId);
        if (sender == null) return;

        await Clients.OthersInGroup($"room_{roomId}")
            .SendAsync("UserTyping", sender.DisplayName);
    }

    private int GetUserId() =>
        int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
