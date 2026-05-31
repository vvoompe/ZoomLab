using System.ComponentModel.DataAnnotations;
using ZoomLab.Web.Models;

namespace ZoomLab.Web.ViewModels;

public class CreateChatRoomViewModel
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public ChatRoomType Type { get; set; } = ChatRoomType.Public;

    public List<string> MemberEmails { get; set; } = [];
}

public class ChatRoomViewModel
{
    public ChatRoom Room { get; set; } = null!;
    public List<MessageViewModel> RecentMessages { get; set; } = [];
    public List<User> Members { get; set; } = [];
    public int CurrentUserId { get; set; }
}

public class MessageViewModel
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public int SenderId { get; set; }
    public DateTime SentAt { get; set; }
    public MessageType Type { get; set; }
    public FileAttachmentViewModel? Attachment { get; set; }
}

public class FileAttachmentViewModel
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
}
