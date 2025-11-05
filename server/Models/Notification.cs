using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.Models
{
    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public string Message { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Title { get; set; }

        public int? UserId { get; set; } // null means broadcast to all users of a role

        [MaxLength(20)]
        public string? TargetRole { get; set; } // Admin, Organizer, Attendee

        public int? EventId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;

        // Navigation properties
        public User? User { get; set; }
        public Event? Event { get; set; }
    }
}

