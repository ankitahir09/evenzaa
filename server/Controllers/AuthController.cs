using EventManagementAPI.DTOs;
using EventManagementAPI.Services;
using EventManagementAPI.Data;
using EventManagementAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace EventManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IOtpService _otpService;

        public AuthController(IAuthService authService, ApplicationDbContext context, IEmailService emailService, IOtpService otpService)
        {
            _authService = authService;
            _context = context;
            _emailService = emailService;
            _otpService = otpService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO loginDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.LoginAsync(loginDto);

            if (result == null)
                return Unauthorized(new { message = "Invalid email or password" });

            return Ok(result);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO registerDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Do not create user yet; ensure email not taken
            if (await _context.Users.AnyAsync(u => u.Email == registerDto.Email))
                return BadRequest(new { message = "Email already exists" });

            var payloadJson = JsonSerializer.Serialize(registerDto);
            var otp = await _otpService.GenerateAsync(registerDto.Email, "Registration", payloadJson);

            var subject = "Evenzaa - Your registration OTP";
            var html = $"<p>Your OTP is <strong>{otp.Code}</strong>. It expires in 5 minutes.</p>";
            await _emailService.SendEmailAsync(registerDto.Email, subject, html);

            return Ok(new { message = "OTP sent to your email. Please verify to complete registration." });
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var otp = await _otpService.VerifyAsync(dto.Email, dto.Code, "Registration");
            if (otp == null)
                return BadRequest(new { message = "Invalid or expired OTP" });

            // Create user from payload
            if (string.IsNullOrEmpty(otp.PayloadJson))
                return BadRequest(new { message = "Missing registration data" });

            var reg = JsonSerializer.Deserialize<RegisterDTO>(otp.PayloadJson);
            if (reg == null)
                return BadRequest(new { message = "Invalid registration data" });

            if (await _context.Users.AnyAsync(u => u.Email == reg.Email))
                return BadRequest(new { message = "Email already exists" });

            var user = new User
            {
                Name = reg.Name,
                Email = reg.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(reg.Password),
                Role = reg.Role,
                Department = reg.Department,
                StudentId = reg.StudentId,
                IsActive = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Account verified and created successfully" });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);
            if (user == null)
            {
                // Do not reveal if email exists
                return Ok(new { message = "If that account exists, a reset link has been sent." });
            }

            var otp = await _otpService.GenerateAsync(dto.Email, "ForgotPassword");
            var subject = "Evenzaa - Your password reset OTP";
            var html = $"<p>Your OTP is <strong>{otp.Code}</strong>. It expires in 5 minutes.</p>";
            await _emailService.SendEmailAsync(dto.Email, subject, html);

            return Ok(new { message = "If that account exists, an OTP has been sent." });
        }

        [HttpPost("verify-forgot-otp")]
        public async Task<IActionResult> VerifyForgotOtp([FromBody] VerifyOtpDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);
            if (user == null)
                return BadRequest(new { message = "Invalid request" });

            var otp = await _otpService.VerifyAsync(dto.Email, dto.Code, "ForgotPassword");
            if (otp == null)
                return BadRequest(new { message = "Invalid or expired OTP" });

            // Issue a reset token valid for 1 hour
            var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                .Replace("=", string.Empty)
                .Replace("+", string.Empty)
                .Replace("/", string.Empty);

            var prt = new PasswordResetToken
            {
                UserId = user.Id,
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
            _context.PasswordResetTokens.Add(prt);
            await _context.SaveChangesAsync();

            return Ok(new { message = "OTP verified. You may reset your password.", resetToken = token });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var token = await _context.PasswordResetTokens
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Token == dto.Token);

            if (token == null || token.IsUsed || token.ExpiresAt < DateTime.UtcNow)
            {
                return BadRequest(new { message = "Invalid or expired token" });
            }

            token.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            token.IsUsed = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Password has been reset successfully" });
        }
    }
}

