using EventManagementAPI.Models;

namespace EventManagementAPI.Services
{
    public interface IOtpService
    {
        Task<OtpVerification> GenerateAsync(string email, string purpose, string? payloadJson = null);
        Task<OtpVerification?> VerifyAsync(string email, string code, string purpose);
    }
}


