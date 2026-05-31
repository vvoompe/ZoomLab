namespace ZoomLab.Web.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Meeting> HostedMeetings { get; set; } = [];
    public ICollection<MeetingParticipant> MeetingParticipants { get; set; } = [];
    public ICollection<Message> Messages { get; set; } = [];
    public ICollection<ChatRoomMember> ChatRoomMemberships { get; set; } = [];
}
