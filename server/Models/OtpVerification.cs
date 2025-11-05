using System.ComponentModel.DataAnnotations;

namespace EventManagementAPI.Models
{
    public class OtpVerification
    {
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(6)]
        public string Code { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public bool IsUsed { get; set; } = false;

        // Purpose: Registration or ForgotPassword
        [MaxLength(30)]
        public string Purpose { get; set; } = "Registration";

        // For Registration flow: store pending user payload (JSON)
        public string? PayloadJson { get; set; }
    }
}


