using System.ComponentModel.DataAnnotations;
using ZoomLab.Web.Models;

namespace ZoomLab.Web.ViewModels;

public class CreateMeetingViewModel
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime? ScheduledAt { get; set; } = DateTime.Now.AddHours(1);

    [Range(15, 480)]
    public int DurationMinutes { get; set; } = 60;

    public List<string> InviteEmails { get; set; } = [];
}

public class MeetingDetailsViewModel
{
    public Meeting Meeting { get; set; } = null!;
    public bool IsHost { get; set; }
    public bool IsParticipant { get; set; }
    public InviteStatus? MyInviteStatus { get; set; }
    public List<MeetingParticipant> Participants { get; set; } = [];
}

public class InviteParticipantViewModel
{
    [Required]
    public int MeetingId { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
