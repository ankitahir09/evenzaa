using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.Models
{
    public class Registration
    {
        public int Id { get; set; }

        [Required]
        public int EventId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Attended, Absent

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        public DateTime? CheckedInAt { get; set; }

        // Navigation properties
        public Event Event { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}

