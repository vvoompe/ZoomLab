using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZoomLab.Web.Services;

namespace ZoomLab.Web.Controllers;

[Authorize]
public class HomeController(MeetingService meetingService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var upcoming = await meetingService.GetUserMeetingsAsync(uid);
        var pending = await meetingService.GetPendingInvitesAsync(uid);

        ViewBag.UpcomingCount = upcoming.Count;
        ViewBag.PendingCount = pending.Count;
        ViewBag.DisplayName = User.FindFirstValue("DisplayName");

        return View(upcoming.Take(5).ToList());
    }
}
