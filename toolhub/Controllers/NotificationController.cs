using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
public class NotificationController : Controller
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationController(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyNotifications()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var items = await _notificationRepository.GetByUserIdAsync(userId);
        var unreadCount = items.Count(n => !n.IsRead);

        return Json(new
        {
            unreadCount,
            notifications = items.Select(n => new
            {
                n.Id,
                n.Content,
                n.IsRead,
                CreatedAt = n.CreatedAt.ToString("MMM dd, HH:mm")
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        await _notificationRepository.MarkAsReadAsync(id, userId);
        var unreadCount = await _notificationRepository.GetUnreadCountAsync(userId);
        return Json(new { success = true, unreadCount });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAsUnread(int id)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        await _notificationRepository.MarkAsUnreadAsync(id, userId);
        var unreadCount = await _notificationRepository.GetUnreadCountAsync(userId);
        return Json(new { success = true, unreadCount });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllAsRead()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        await _notificationRepository.MarkAllAsReadAsync(userId);
        return Json(new { success = true, unreadCount = 0 });
    }
}
