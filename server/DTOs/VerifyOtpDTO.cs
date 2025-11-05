using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.DTOs
{
    public class VerifyOtpDTO
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(6)]
        public string Code { get; set; } = string.Empty;
    }
}


