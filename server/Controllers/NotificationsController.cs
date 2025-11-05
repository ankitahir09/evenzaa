using EventManagementAPI.Data;
using EventManagementAPI.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public NotificationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications([FromQuery] bool? unreadOnly)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var query = _context.Notifications
                .Where(n => n.UserId == userId || (n.UserId == null && n.TargetRole == userRole))
                .AsQueryable();

            if (unreadOnly == true)
                query = query.Where(n => !n.IsRead);

            var notifications = await query
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .ToListAsync();

            var notificationsDto = notifications.Select(n => new NotificationDTO
            {
                Id = n.Id,
                Message = n.Message,
                Title = n.Title,
                EventId = n.EventId,
                CreatedAt = n.CreatedAt,
                IsRead = n.IsRead
            }).ToList();

            return Ok(notificationsDto);
        }

        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && 
                    (n.UserId == userId || (n.UserId == null && n.TargetRole == userRole)));

            if (notification == null)
                return NotFound();

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Notification marked as read" });
        }

        [HttpPut("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var notifications = await _context.Notifications
                .Where(n => !n.IsRead && 
                    (n.UserId == userId || (n.UserId == null && n.TargetRole == userRole)))
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "All notifications marked as read" });
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var count = await _context.Notifications
                .CountAsync(n => !n.IsRead && 
                    (n.UserId == userId || (n.UserId == null && n.TargetRole == userRole)));

            return Ok(new { count });
        }
    }
}

