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
    public class EventsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public EventsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetEvents(
            [FromQuery] string? category,
            [FromQuery] string? department,
            [FromQuery] string? status,
            [FromQuery] string? search)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userIdInt = userId != null ? int.Parse(userId) : 0;

            var query = _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Registrations)
                .AsQueryable();

            // Filters
            if (!string.IsNullOrEmpty(category))
                query = query.Where(e => e.Category == category);
            if (!string.IsNullOrEmpty(department))
                query = query.Where(e => e.Department == department);
            if (!string.IsNullOrEmpty(status))
                query = query.Where(e => e.Status == status);
            if (!string.IsNullOrEmpty(search))
                query = query.Where(e => e.Title.Contains(search) || e.Description.Contains(search));

            var events = await query
                .OrderByDescending(e => e.EventDateTime)
                .ToListAsync();

            var eventsDto = events.Select(e => MapToEventDTO(e, userIdInt)).ToList();

            return Ok(eventsDto);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetEvent(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userIdInt = userId != null ? int.Parse(userId) : 0;

            var eventEntity = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (eventEntity == null)
                return NotFound();

            return Ok(MapToEventDTO(eventEntity, userIdInt));
        }

        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> CreateEvent([FromBody] CreateEventDTO createEventDto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                if (createEventDto.RegistrationDeadline > createEventDto.EventDateTime)
                    return BadRequest(new { message = "Registration deadline must be before or on the event date." });

                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var eventEntity = new Event
                {
                    Title = createEventDto.Title,
                    Description = createEventDto.Description,
                    BannerUrl = createEventDto.BannerUrl,
                    Venue = createEventDto.Venue,
                    EventDateTime = createEventDto.EventDateTime,
                    Department = createEventDto.Department,
                    Category = createEventDto.Category,
                    ParticipantLimit = createEventDto.ParticipantLimit,
                    RegistrationDeadline = createEventDto.RegistrationDeadline,
                    Rules = createEventDto.Rules,
                    Status = "Pending",
                    OrganizerId = userId
                };

                _context.Events.Add(eventEntity);
                await _context.SaveChangesAsync();

                // Notify Admins about new event
                var adminNotification = new Notification
                {
                    Title = "New Event Created",
                    Message = $"New Event Created by {User.FindFirstValue(ClaimTypes.Name)}: {eventEntity.Title}",
                    TargetRole = "Admin",
                    EventId = eventEntity.Id
                };
                _context.Notifications.Add(adminNotification);
                await _context.SaveChangesAsync();

                await _context.Entry(eventEntity).Reference(e => e.Organizer).LoadAsync();
                await _context.Entry(eventEntity).Collection(e => e.Registrations).LoadAsync();

                return CreatedAtAction(nameof(GetEvent), new { id = eventEntity.Id }, MapToEventDTO(eventEntity, userId));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[CreateEvent Error] {ex}");
                return StatusCode(500, new { message = "Failed to create event", error = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> UpdateEvent(int id, [FromBody] UpdateEventDTO updateEventDto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var eventEntity = await _context.Events.FindAsync(id);
            if (eventEntity == null)
                return NotFound();

            // Only organizer can edit their own events, or admin can edit any
            if (eventEntity.OrganizerId != userId && userRole != "Admin")
                return Forbid();

            if (!string.IsNullOrEmpty(updateEventDto.Title))
                eventEntity.Title = updateEventDto.Title;
            if (!string.IsNullOrEmpty(updateEventDto.Description))
                eventEntity.Description = updateEventDto.Description;
            if (updateEventDto.BannerUrl != null)
                eventEntity.BannerUrl = updateEventDto.BannerUrl;
            if (!string.IsNullOrEmpty(updateEventDto.Venue))
                eventEntity.Venue = updateEventDto.Venue;
            if (updateEventDto.EventDateTime.HasValue)
                eventEntity.EventDateTime = updateEventDto.EventDateTime.Value;
            if (!string.IsNullOrEmpty(updateEventDto.Department))
                eventEntity.Department = updateEventDto.Department;
            if (!string.IsNullOrEmpty(updateEventDto.Category))
                eventEntity.Category = updateEventDto.Category;
            if (updateEventDto.ParticipantLimit.HasValue)
                eventEntity.ParticipantLimit = updateEventDto.ParticipantLimit;
            if (updateEventDto.RegistrationDeadline.HasValue)
                eventEntity.RegistrationDeadline = updateEventDto.RegistrationDeadline.Value;
            if (!string.IsNullOrEmpty(updateEventDto.Status))
                eventEntity.Status = updateEventDto.Status;
            if (updateEventDto.Rules != null)
                eventEntity.Rules = updateEventDto.Rules;

            // Server-side validation after applying changes
            if (eventEntity.RegistrationDeadline > eventEntity.EventDateTime)
                return BadRequest(new { message = "Registration deadline must be before or on the event date." });

            await _context.SaveChangesAsync();

            // Notify registered attendees about the update
            var registeredUserIds = await _context.Registrations
                .Where(r => r.EventId == id && (r.Status == "Approved" || r.Status == "Pending"))
                .Select(r => r.UserId)
                .Distinct()
                .ToListAsync();

            if (registeredUserIds.Count > 0)
            {
                var attendeeNotifications = registeredUserIds.Select(uid => new Notification
                {
                    Title = "Event Updated",
                    Message = $"Event '{eventEntity.Title}' has been updated by the organizer.",
                    UserId = uid,
                    EventId = id
                });
                _context.Notifications.AddRange(attendeeNotifications);
                await _context.SaveChangesAsync();
            }

            await _context.Entry(eventEntity).Reference(e => e.Organizer).LoadAsync();
            await _context.Entry(eventEntity).Collection(e => e.Registrations).LoadAsync();

            return Ok(MapToEventDTO(eventEntity, userId));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userRole = User.FindFirstValue(ClaimTypes.Role);

            var eventEntity = await _context.Events.FindAsync(id);
            if (eventEntity == null)
                return NotFound();

            if (eventEntity.OrganizerId != userId && userRole != "Admin")
                return Forbid();

            _context.Events.Remove(eventEntity);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpPost("{id}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApproveEvent(int id)
        {
            var eventEntity = await _context.Events.FindAsync(id);
            if (eventEntity == null)
                return NotFound();

            eventEntity.Status = "Approved";
            await _context.SaveChangesAsync();

            // Create notification for organizer
            var notification = new Notification
            {
                Message = $"Your event '{eventEntity.Title}' has been approved.",
                Title = "Event Approved",
                UserId = eventEntity.OrganizerId,
                EventId = id
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Event approved successfully" });
        }

        [HttpPost("{id}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectEvent(int id)
        {
            var eventEntity = await _context.Events.FindAsync(id);
            if (eventEntity == null)
                return NotFound();

            eventEntity.Status = "Cancelled";
            await _context.SaveChangesAsync();

            // Create notification for organizer
            var notification = new Notification
            {
                Message = $"Your event '{eventEntity.Title}' has been rejected.",
                Title = "Event Rejected",
                UserId = eventEntity.OrganizerId,
                EventId = id
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Event rejected successfully" });
        }

        private EventDTO MapToEventDTO(Event eventEntity, int userId)
        {
            return new EventDTO
            {
                Id = eventEntity.Id,
                Title = eventEntity.Title,
                Description = eventEntity.Description,
                BannerUrl = eventEntity.BannerUrl,
                Venue = eventEntity.Venue,
                EventDateTime = eventEntity.EventDateTime,
                Department = eventEntity.Department,
                Category = eventEntity.Category,
                ParticipantLimit = eventEntity.ParticipantLimit,
                RegistrationDeadline = eventEntity.RegistrationDeadline,
                Status = eventEntity.Status,
                Rules = eventEntity.Rules,
                OrganizerId = eventEntity.OrganizerId,
                OrganizerName = eventEntity.Organizer.Name,
                CreatedAt = eventEntity.CreatedAt,
                RegistrationCount = eventEntity.Registrations.Count(r => r.Status == "Approved"),
                IsRegistered = userId > 0 && eventEntity.Registrations.Any(r => r.UserId == userId)
            };
        }
    }
}

