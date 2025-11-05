using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.DTOs
{
    public class RegisterDTO
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Department { get; set; }

        [MaxLength(50)]
        public string? StudentId { get; set; }

        [MaxLength(20)]
        public string Role { get; set; } = "Attendee";
    }
}

