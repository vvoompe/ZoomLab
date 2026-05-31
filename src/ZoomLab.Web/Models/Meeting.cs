namespace ZoomLab.Web.Models;

public enum MeetingStatus { Scheduled, Active, Ended, Cancelled }

public class Meeting
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public MeetingStatus Status { get; set; } = MeetingStatus.Scheduled;
    public string RoomCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int HostId { get; set; }
    public User Host { get; set; } = null!;

    public ICollection<MeetingParticipant> Participants { get; set; } = [];
}
