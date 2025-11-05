using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? BannerUrl { get; set; }

        [Required]
        [MaxLength(100)]
        public string Venue { get; set; } = string.Empty;

        [Required]
        public DateTime EventDateTime { get; set; }

        [Required]
        [MaxLength(100)]
        public string Department { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } = string.Empty; // Academic, Sports, Cultural, etc.

        public int? ParticipantLimit { get; set; }

        [Required]
        public DateTime RegistrationDeadline { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Upcoming, Ongoing, Completed, Cancelled

        [MaxLength(1000)]
        public string? Rules { get; set; }

        [Required]
        public int OrganizerId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public User Organizer { get; set; } = null!;
        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    }
}

