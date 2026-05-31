using Microsoft.EntityFrameworkCore;
using ZoomLab.Web.Data;
using ZoomLab.Web.Models;
using ZoomLab.Web.ViewModels;

namespace ZoomLab.Web.Services;

public class MeetingService(AppDbContext db)
{
    public async Task<Meeting> CreateAsync(CreateMeetingViewModel vm, int hostId)
    {
        var meeting = new Meeting
        {
            Title = vm.Title,
            Description = vm.Description,
            ScheduledAt = DateTime.SpecifyKind(vm.ScheduledAt!.Value, DateTimeKind.Local).ToUniversalTime(),
            DurationMinutes = vm.DurationMinutes,
            HostId = hostId,
            RoomCode = GenerateRoomCode(),
            Status = MeetingStatus.Scheduled
        };

        db.Meetings.Add(meeting);
        await db.SaveChangesAsync();

        db.MeetingParticipants.Add(new MeetingParticipant
        {
            MeetingId = meeting.Id,
            UserId = hostId,
            Role = ParticipantRole.Host,
            InviteStatus = InviteStatus.Accepted
        });

        foreach (var email in vm.InviteEmails.Where(e => !string.IsNullOrWhiteSpace(e)))
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user != null && user.Id != hostId)
            {
                db.MeetingParticipants.Add(new MeetingParticipant
                {
                    MeetingId = meeting.Id,
                    UserId = user.Id,
                    Role = ParticipantRole.Participant,
                    InviteStatus = InviteStatus.Pending
                });
            }
        }

        await db.SaveChangesAsync();
        return meeting;
    }

    public async Task<List<Meeting>> GetUserMeetingsAsync(int userId)
    {
        return await db.Meetings
            .Include(m => m.Host)
            .Include(m => m.Participants).ThenInclude(p => p.User)
            .Where(m => m.HostId == userId ||
                        m.Participants.Any(p => p.UserId == userId && p.InviteStatus == InviteStatus.Accepted))
            .OrderBy(m => m.ScheduledAt)
            .ToListAsync();
    }

    public async Task<List<Meeting>> GetPendingInvitesAsync(int userId)
    {
        return await db.Meetings
            .Include(m => m.Host)
            .Where(m => m.Participants.Any(p => p.UserId == userId && p.InviteStatus == InviteStatus.Pending))
            .ToListAsync();
    }

    public async Task<Meeting?> GetByIdAsync(int id)
    {
        return await db.Meetings
            .Include(m => m.Host)
            .Include(m => m.Participants).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<bool> InviteUserAsync(int meetingId, string email, int requesterId)
    {
        var meeting = await db.Meetings.FindAsync(meetingId);
        if (meeting == null || meeting.HostId != requesterId) return false;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null) return false;

        var existing = await db.MeetingParticipants
            .AnyAsync(p => p.MeetingId == meetingId && p.UserId == user.Id);
        if (existing) return false;

        db.MeetingParticipants.Add(new MeetingParticipant
        {
            MeetingId = meetingId,
            UserId = user.Id,
            Role = ParticipantRole.Participant,
            InviteStatus = InviteStatus.Pending
        });

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RespondToInviteAsync(int meetingId, int userId, bool accept)
    {
        var participant = await db.MeetingParticipants
            .FirstOrDefaultAsync(p => p.MeetingId == meetingId && p.UserId == userId);
        if (participant == null) return false;

        participant.InviteStatus = accept ? InviteStatus.Accepted : InviteStatus.Declined;
        participant.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateStatusAsync(int meetingId, MeetingStatus status, int requesterId)
    {
        var meeting = await db.Meetings.FindAsync(meetingId);
        if (meeting == null || meeting.HostId != requesterId) return false;

        meeting.Status = status;
        await db.SaveChangesAsync();
        return true;
    }

    private static string GenerateRoomCode() =>
        Guid.NewGuid().ToString("N")[..10].ToUpper();
}
