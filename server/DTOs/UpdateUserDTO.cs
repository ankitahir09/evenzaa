using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.DTOs
{
    public class UpdateUserDTO
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        // Optional; if provided, must meet min length
        [MinLength(6)]
        public string? Password { get; set; }

        [Required]
        [MaxLength(20)]
        public string Role { get; set; } = "Attendee";

        [MaxLength(100)]
        public string? Department { get; set; }

        [MaxLength(50)]
        public string? StudentId { get; set; }
    }
}


