using Microsoft.EntityFrameworkCore;
using ZoomLab.Web.Data;
using ZoomLab.Web.Models;
using ZoomLab.Web.ViewModels;

namespace ZoomLab.Web.Services;

public class ChatService(AppDbContext db)
{
    public async Task<ChatRoom> CreateRoomAsync(CreateChatRoomViewModel vm, int creatorId)
    {
        var room = new ChatRoom
        {
            Name = vm.Name,
            Type = vm.Type,
            CreatedById = creatorId
        };

        db.ChatRooms.Add(room);
        await db.SaveChangesAsync();

        db.ChatRoomMembers.Add(new ChatRoomMember { ChatRoomId = room.Id, UserId = creatorId });

        foreach (var email in vm.MemberEmails.Where(e => !string.IsNullOrWhiteSpace(e)))
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user != null && user.Id != creatorId)
                db.ChatRoomMembers.Add(new ChatRoomMember { ChatRoomId = room.Id, UserId = user.Id });
        }

        await db.SaveChangesAsync();
        return room;
    }

    public async Task<ChatRoom?> CreateDirectRoomAsync(int userId, int targetUserId)
    {
        var existing = await db.ChatRooms
            .Include(r => r.Members)
            .Where(r => r.Type == ChatRoomType.Direct &&
                        r.Members.Any(m => m.UserId == userId) &&
                        r.Members.Any(m => m.UserId == targetUserId))
            .FirstOrDefaultAsync();

        if (existing != null) return existing;

        var targetUser = await db.Users.FindAsync(targetUserId);
        var currentUser = await db.Users.FindAsync(userId);
        if (targetUser == null || currentUser == null) return null;

        var room = new ChatRoom
        {
            Name = $"{currentUser.DisplayName}, {targetUser.DisplayName}",
            Type = ChatRoomType.Direct,
            CreatedById = userId
        };

        db.ChatRooms.Add(room);
        await db.SaveChangesAsync();

        db.ChatRoomMembers.AddRange(
            new ChatRoomMember { ChatRoomId = room.Id, UserId = userId },
            new ChatRoomMember { ChatRoomId = room.Id, UserId = targetUserId }
        );
        await db.SaveChangesAsync();
        return room;
    }

    public async Task<List<ChatRoom>> GetUserRoomsAsync(int userId)
    {
        return await db.ChatRooms
            .Include(r => r.Members).ThenInclude(m => m.User)
            .Include(r => r.Messages.OrderByDescending(msg => msg.SentAt).Take(1))
            .Where(r => r.Members.Any(m => m.UserId == userId))
            .OrderByDescending(r => r.Messages.Max(m => (DateTime?)m.SentAt) ?? r.CreatedAt)
            .ToListAsync();
    }

    public async Task<ChatRoom?> GetRoomAsync(int roomId, int userId)
    {
        var room = await db.ChatRooms
            .Include(r => r.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room == null) return null;
        if (room.Type != ChatRoomType.Public && !room.Members.Any(m => m.UserId == userId))
            return null;

        return room;
    }

    public async Task<List<Message>> GetMessagesAsync(int roomId, int userId, int page = 1, int pageSize = 50)
    {
        var room = await db.ChatRooms
            .Include(r => r.Members)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room == null) return [];
        if (room.Type != ChatRoomType.Public && !room.Members.Any(m => m.UserId == userId))
            return [];

        return await db.Messages
            .Include(m => m.Sender)
            .Include(m => m.Attachment)
            .Where(m => m.ChatRoomId == roomId)
            .OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .OrderBy(m => m.SentAt)
            .ToListAsync();
    }

    public async Task<Message> SaveMessageAsync(int roomId, int senderId, string content, FileAttachment? attachment = null)
    {
        var msg = new Message
        {
            ChatRoomId = roomId,
            SenderId = senderId,
            Content = content,
            Type = attachment != null ? MessageType.File : MessageType.Text,
            SentAt = DateTime.UtcNow
        };

        db.Messages.Add(msg);
        await db.SaveChangesAsync();

        if (attachment != null)
        {
            attachment.MessageId = msg.Id;
            db.FileAttachments.Add(attachment);
            await db.SaveChangesAsync();
        }

        return await db.Messages
            .Include(m => m.Sender)
            .Include(m => m.Attachment)
            .FirstAsync(m => m.Id == msg.Id);
    }

    public async Task<bool> AddMemberAsync(int roomId, string email, int requesterId)
    {
        var room = await db.ChatRooms.Include(r => r.Members).FirstOrDefaultAsync(r => r.Id == roomId);
        if (room == null || room.CreatedById != requesterId) return false;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null) return false;

        if (room.Members.Any(m => m.UserId == user.Id)) return false;

        db.ChatRoomMembers.Add(new ChatRoomMember { ChatRoomId = roomId, UserId = user.Id });
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<User>> GetAllUsersExceptAsync(int userId)
    {
        return await db.Users.Where(u => u.Id != userId).ToListAsync();
    }
}
