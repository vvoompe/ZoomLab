using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace ZoomLab.Web.Hubs;

[Authorize]
public class VideoHub : Hub
{
    private static readonly ConcurrentDictionary<string, List<ParticipantInfo>> Rooms = new();
    private static readonly ConcurrentDictionary<string, string> ConnectionRoom = new();

    public record ParticipantInfo(string ConnectionId, string DisplayName, int UserId);

    public async Task<List<ParticipantInfo>> JoinRoom(string roomCode)
    {
        var displayName = Context.User!.FindFirstValue("DisplayName")!;
        var userId = int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

        await Groups.AddToGroupAsync(Context.ConnectionId, roomCode);
        ConnectionRoom[Context.ConnectionId] = roomCode;

        var participants = Rooms.GetOrAdd(roomCode, _ => []);
        List<ParticipantInfo> existing;

        lock (participants)
        {
            existing = participants.ToList();
            participants.RemoveAll(p => p.ConnectionId == Context.ConnectionId);
            participants.Add(new ParticipantInfo(Context.ConnectionId, displayName, userId));
        }

        await Clients.OthersInGroup(roomCode)
            .SendAsync("UserJoined", Context.ConnectionId, displayName);

        return existing;
    }

    public async Task SendOffer(string targetConnectionId, string sdp)
    {
        var displayName = Context.User!.FindFirstValue("DisplayName")!;
        await Clients.Client(targetConnectionId)
            .SendAsync("ReceiveOffer", Context.ConnectionId, displayName, sdp);
    }

    public async Task SendAnswer(string targetConnectionId, string sdp)
    {
        await Clients.Client(targetConnectionId)
            .SendAsync("ReceiveAnswer", Context.ConnectionId, sdp);
    }

    public async Task BroadcastMediaState(string roomCode, bool camOn, bool micOn)
    {
        await Clients.OthersInGroup(roomCode)
            .SendAsync("MediaStateChanged", Context.ConnectionId, camOn, micOn);
    }

    public async Task SendIceCandidate(string targetConnectionId, string candidate, int sdpMLineIndex, string sdpMid)
    {
        await Clients.Client(targetConnectionId)
            .SendAsync("ReceiveIceCandidate", Context.ConnectionId, candidate, sdpMLineIndex, sdpMid);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var displayName = Context.User?.FindFirstValue("DisplayName") ?? "";

        if (ConnectionRoom.TryRemove(Context.ConnectionId, out var roomCode))
        {
            if (Rooms.TryGetValue(roomCode, out var participants))
            {
                lock (participants)
                    participants.RemoveAll(p => p.ConnectionId == Context.ConnectionId);

                if (participants.Count == 0)
                    Rooms.TryRemove(roomCode, out _);
            }

            await Clients.OthersInGroup(roomCode)
                .SendAsync("UserLeft", Context.ConnectionId, displayName);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
