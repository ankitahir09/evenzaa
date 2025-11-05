using EventManagementAPI.Data;
using EventManagementAPI.DTOs;
using EventManagementAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RegistrationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RegistrationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "Attendee")]
        public async Task<IActionResult> RegisterForEvent([FromBody] int eventId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var eventEntity = await _context.Events
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (eventEntity == null)
                return NotFound(new { message = "Event not found" });

            if (eventEntity.Status != "Approved" && eventEntity.Status != "Upcoming")
                return BadRequest(new { message = "Event is not available for registration" });

            if (DateTime.UtcNow > eventEntity.RegistrationDeadline)
                return BadRequest(new { message = "Registration deadline has passed" });

            if (eventEntity.ParticipantLimit.HasValue &&
                eventEntity.Registrations.Count(r => r.Status == "Approved") >= eventEntity.ParticipantLimit)
                return BadRequest(new { message = "Event is full" });

            if (await _context.Registrations.AnyAsync(r => r.EventId == eventId && r.UserId == userId))
                return BadRequest(new { message = "Already registered for this event" });

            var registration = new Registration
            {
                EventId = eventId,
                UserId = userId,
                Status = "Approved" // Auto-approve for now, can be changed to "Pending" if manual approval needed
            };

            _context.Registrations.Add(registration);

            // Create notification
            var notification = new Notification
            {
                Message = $"You have successfully registered for '{eventEntity.Title}'.",
                Title = "Registration Confirmed",
                UserId = userId,
                EventId = eventId
            };
            _context.Notifications.Add(notification);

            await _context.SaveChangesAsync();

            return Ok(new { message = "Registered successfully" });
        }

        [HttpDelete("{eventId}")]
        [Authorize(Roles = "Attendee")]
        public async Task<IActionResult> UnregisterFromEvent(int eventId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var registration = await _context.Registrations
                .FirstOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId);

            if (registration == null)
                return NotFound(new { message = "Registration not found" });

            _context.Registrations.Remove(registration);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Unregistered successfully" });
        }

        [HttpGet("my")]
        [Authorize(Roles = "Attendee")]
        public async Task<IActionResult> GetMyRegistrations([FromQuery] string? status)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var query = _context.Registrations
                .Include(r => r.Event)
                    .ThenInclude(e => e!.Organizer)
                .Include(r => r.User)
                .Where(r => r.UserId == userId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(r => r.Status == status);

            var registrations = await query
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();

            var registrationsDto = registrations.Select(r => new RegistrationDTO
            {
                Id = r.Id,
                EventId = r.EventId,
                UserId = r.UserId,
                UserName = r.User.Name,
                UserEmail = r.User.Email,
                StudentId = r.User.StudentId,
                Status = r.Status,
                RegisteredAt = r.RegisteredAt,
                CheckedInAt = r.CheckedInAt,
                Event = r.Event != null ? new EventDTO
                {
                    Id = r.Event.Id,
                    Title = r.Event.Title,
                    Description = r.Event.Description,
                    BannerUrl = r.Event.BannerUrl,
                    Venue = r.Event.Venue,
                    EventDateTime = r.Event.EventDateTime,
                    Department = r.Event.Department,
                    Category = r.Event.Category,
                    Status = r.Event.Status,
                    OrganizerName = r.Event.Organizer.Name
                } : null
            }).ToList();

            return Ok(registrationsDto);
        }

        [HttpGet("event/{eventId}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> GetEventRegistrations(int eventId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var eventEntity = await _context.Events.FindAsync(eventId);
            if (eventEntity == null)
                return NotFound();

            if (eventEntity.OrganizerId != userId && userRole != "Admin")
                return Forbid();

            var registrations = await _context.Registrations
                .Include(r => r.User)
                .Where(r => r.EventId == eventId)
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();

            var registrationsDto = registrations.Select(r => new RegistrationDTO
            {
                Id = r.Id,
                EventId = r.EventId,
                UserId = r.UserId,
                UserName = r.User.Name,
                UserEmail = r.User.Email,
                StudentId = r.User.StudentId,
                Status = r.Status,
                RegisteredAt = r.RegisteredAt,
                CheckedInAt = r.CheckedInAt
            }).ToList();

            return Ok(registrationsDto);
        }

        [HttpPut("{id}/approve")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> ApproveRegistration(int id)
        {
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (registration == null)
                return NotFound();

            registration.Status = "Approved";
            await _context.SaveChangesAsync();

            // Create notification
            var notification = new Notification
            {
                Message = $"Your registration for '{registration.Event.Title}' has been approved.",
                Title = "Registration Approved",
                UserId = registration.UserId,
                EventId = registration.EventId
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Registration approved" });
        }

        [HttpPut("{id}/reject")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> RejectRegistration(int id)
        {
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (registration == null)
                return NotFound();

            registration.Status = "Rejected";
            await _context.SaveChangesAsync();

            // Create notification
            var notification = new Notification
            {
                Message = $"Your registration for '{registration.Event.Title}' has been rejected.",
                Title = "Registration Rejected",
                UserId = registration.UserId,
                EventId = registration.EventId
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Registration rejected" });
        }

        [HttpPost("{id}/checkin")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> CheckIn(int id)
        {
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (registration == null)
                return NotFound();

            registration.Status = "Attended";
            registration.CheckedInAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Checked in successfully" });
        }
    }
}

