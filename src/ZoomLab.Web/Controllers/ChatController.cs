using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZoomLab.Web.Services;
using ZoomLab.Web.ViewModels;

namespace ZoomLab.Web.Controllers;

[Authorize]
public class ChatController(ChatService chatService, FileUploadService fileUploadService) : Controller
{
    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var rooms = await chatService.GetUserRoomsAsync(CurrentUserId);
        var users = await chatService.GetAllUsersExceptAsync(CurrentUserId);
        ViewBag.AllUsers = users;
        return View(rooms);
    }

    [HttpGet]
    public async Task<IActionResult> Room(int id)
    {
        var uid = CurrentUserId;
        var room = await chatService.GetRoomAsync(id, uid);
        if (room == null) return NotFound();

        var messages = await chatService.GetMessagesAsync(id, uid);

        var vm = new ChatRoomViewModel
        {
            Room = room,
            RecentMessages = messages.Select(m => new MessageViewModel
            {
                Id = m.Id,
                Content = m.Content,
                SenderId = m.SenderId,
                SenderName = m.Sender.DisplayName,
                SentAt = m.SentAt,
                Type = m.Type,
                Attachment = m.Attachment == null ? null : new FileAttachmentViewModel
                {
                    Id = m.Attachment.Id,
                    FileName = m.Attachment.FileName,
                    StoredFileName = m.Attachment.StoredFileName,
                    ContentType = m.Attachment.ContentType,
                    FileSize = m.Attachment.FileSize
                }
            }).ToList(),
            Members = room.Members.Select(m => m.User).ToList(),
            CurrentUserId = uid
        };

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateChatRoomViewModel vm)
    {
        if (!ModelState.IsValid)
            return RedirectToAction(nameof(Index));

        var room = await chatService.CreateRoomAsync(vm, CurrentUserId);
        return RedirectToAction(nameof(Room), new { id = room.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Direct(int targetUserId)
    {
        var room = await chatService.CreateDirectRoomAsync(CurrentUserId, targetUserId);
        if (room == null) return BadRequest();
        return RedirectToAction(nameof(Room), new { id = room.Id });
    }

    [HttpPost]
    public async Task<IActionResult> AddMember(int roomId, string email)
    {
        await chatService.AddMemberAsync(roomId, email, CurrentUserId);
        return RedirectToAction(nameof(Room), new { id = roomId });
    }

    [HttpPost]
    public async Task<IActionResult> UploadFile(int roomId, IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "Файл не вибрано" });

        var uid = CurrentUserId;
        var room = await chatService.GetRoomAsync(roomId, uid);
        if (room == null) return Forbid();

        var attachment = await fileUploadService.UploadAsync(file);
        if (attachment == null)
            return BadRequest(new { error = "Файл занадто великий (макс 20 МБ)" });

        var msg = await chatService.SaveMessageAsync(roomId, uid, file.FileName, attachment);

        return Ok(new
        {
            id = msg.Id,
            content = msg.Content,
            senderId = msg.SenderId,
            senderName = msg.Sender.DisplayName,
            sentAt = msg.SentAt,
            type = (int)msg.Type,
            attachment = new
            {
                id = msg.Attachment!.Id,
                fileName = msg.Attachment.FileName,
                storedFileName = msg.Attachment.StoredFileName,
                contentType = msg.Attachment.ContentType,
                fileSize = msg.Attachment.FileSize
            }
        });
    }
}
