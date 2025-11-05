using EventManagementAPI.Data;
using EventManagementAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagementAPI.Services
{
    public class OtpService : IOtpService
    {
        private readonly ApplicationDbContext _context;

        public OtpService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<OtpVerification> GenerateAsync(string email, string purpose, string? payloadJson = null)
        {
            // Invalidate previous active OTPs for the same purpose
            var prev = await _context.OtpVerifications
                .Where(o => o.Email == email && o.Purpose == purpose && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();
            foreach (var p in prev)
            {
                p.IsUsed = true;
            }

            var code = new Random().Next(100000, 999999).ToString();
            var otp = new OtpVerification
            {
                Email = email,
                Code = code,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                Purpose = purpose,
                PayloadJson = payloadJson
            };

            _context.OtpVerifications.Add(otp);
            await _context.SaveChangesAsync();
            return otp;
        }

        public async Task<OtpVerification?> VerifyAsync(string email, string code, string purpose)
        {
            var otp = await _context.OtpVerifications
                .Where(o => o.Email == email && o.Purpose == purpose && !o.IsUsed)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync();

            if (otp == null || otp.Code != code || otp.ExpiresAt < DateTime.UtcNow)
            {
                return null;
            }

            otp.IsUsed = true;
            await _context.SaveChangesAsync();
            return otp;
        }
    }
}


