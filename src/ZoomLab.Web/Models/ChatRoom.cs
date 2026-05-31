namespace ZoomLab.Web.Models;

public enum ChatRoomType { Public, Private, Direct }

public class ChatRoom
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ChatRoomType Type { get; set; } = ChatRoomType.Public;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;

    public ICollection<ChatRoomMember> Members { get; set; } = [];
    public ICollection<Message> Messages { get; set; } = [];
}
