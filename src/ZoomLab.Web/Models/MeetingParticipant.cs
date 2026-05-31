namespace ZoomLab.Web.Models;

public enum ParticipantRole { Host, Participant }
public enum InviteStatus { Pending, Accepted, Declined }

public class MeetingParticipant
{
    public int Id { get; set; }
    public int MeetingId { get; set; }
    public Meeting Meeting { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public ParticipantRole Role { get; set; } = ParticipantRole.Participant;
    public InviteStatus InviteStatus { get; set; } = InviteStatus.Pending;
    public DateTime InvitedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
}
