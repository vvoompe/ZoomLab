using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZoomLab.Web.Models;
using ZoomLab.Web.Services;
using ZoomLab.Web.ViewModels;

namespace ZoomLab.Web.Controllers;

[Authorize]
public class MeetingController(MeetingService meetingService) : Controller
{
    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var meetings = await meetingService.GetUserMeetingsAsync(CurrentUserId);
        var pending = await meetingService.GetPendingInvitesAsync(CurrentUserId);
        ViewBag.PendingInvites = pending;
        return View(meetings);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateMeetingViewModel
    {
        ScheduledAt = DateTime.Now.AddHours(1)
    });

    [HttpPost]
    public async Task<IActionResult> Create(CreateMeetingViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        if (vm.ScheduledAt == null)
        {
            ModelState.AddModelError(nameof(vm.ScheduledAt), "Вкажіть дату та час зустрічі");
            return View(vm);
        }

        if (vm.ScheduledAt.Value < DateTime.Now.AddMinutes(-30))
        {
            ModelState.AddModelError(nameof(vm.ScheduledAt), "Час зустрічі не може бути у минулому");
            return View(vm);
        }

        var meeting = await meetingService.CreateAsync(vm, CurrentUserId);
        return RedirectToAction(nameof(Details), new { id = meeting.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var meeting = await meetingService.GetByIdAsync(id);
        if (meeting == null) return NotFound();

        var uid = CurrentUserId;
        var myParticipant = meeting.Participants.FirstOrDefault(p => p.UserId == uid);

        if (meeting.HostId != uid && myParticipant == null)
            return Forbid();

        var vm = new MeetingDetailsViewModel
        {
            Meeting = meeting,
            IsHost = meeting.HostId == uid,
            IsParticipant = myParticipant != null,
            MyInviteStatus = myParticipant?.InviteStatus,
            Participants = [.. meeting.Participants.OrderBy(p => p.Role)]
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Room(int id)
    {
        var meeting = await meetingService.GetByIdAsync(id);
        if (meeting == null) return NotFound();

        var uid = CurrentUserId;
        var participant = meeting.Participants.FirstOrDefault(p => p.UserId == uid);

        if (meeting.HostId != uid && (participant == null || participant.InviteStatus != InviteStatus.Accepted))
            return Forbid();

        return View(meeting);
    }

    [HttpPost]
    public async Task<IActionResult> Invite(InviteParticipantViewModel vm)
    {
        if (!ModelState.IsValid)
            return RedirectToAction(nameof(Details), new { id = vm.MeetingId });

        var ok = await meetingService.InviteUserAsync(vm.MeetingId, vm.Email, CurrentUserId);
        TempData[ok ? "Success" : "Error"] = ok
            ? $"Запрошення надіслано на {vm.Email}"
            : "Не вдалося надіслати запрошення";

        return RedirectToAction(nameof(Details), new { id = vm.MeetingId });
    }

    [HttpPost]
    public async Task<IActionResult> Respond(int meetingId, bool accept)
    {
        await meetingService.RespondToInviteAsync(meetingId, CurrentUserId, accept);
        return RedirectToAction(nameof(Details), new { id = meetingId });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, MeetingStatus status)
    {
        await meetingService.UpdateStatusAsync(id, status, CurrentUserId);
        return RedirectToAction(nameof(Details), new { id });
    }
}
