using Microsoft.EntityFrameworkCore;
using ZoomLab.Web.Models;

namespace ZoomLab.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<MeetingParticipant> MeetingParticipants => Set<MeetingParticipant>();
    public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
    public DbSet<ChatRoomMember> ChatRoomMembers => Set<ChatRoomMember>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<FileAttachment> FileAttachments => Set<FileAttachment>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>()
            .HasIndex(u => u.Email).IsUnique();
        mb.Entity<User>()
            .HasIndex(u => u.Username).IsUnique();

        mb.Entity<Meeting>()
            .HasOne(m => m.Host)
            .WithMany(u => u.HostedMeetings)
            .HasForeignKey(m => m.HostId)
            .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<MeetingParticipant>()
            .HasIndex(mp => new { mp.MeetingId, mp.UserId }).IsUnique();

        mb.Entity<ChatRoomMember>()
            .HasIndex(cm => new { cm.ChatRoomId, cm.UserId }).IsUnique();

        mb.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany(u => u.Messages)
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
