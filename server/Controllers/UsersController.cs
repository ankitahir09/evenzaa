using EventManagementAPI.Data;
using EventManagementAPI.DTOs;
using EventManagementAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers([FromQuery] string? role, [FromQuery] string? search)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(role))
                query = query.Where(u => u.Role == role);
            if (!string.IsNullOrEmpty(search))
                query = query.Where(u => u.Name.Contains(search) || u.Email.Contains(search));

            var users = await query
                .OrderBy(u => u.Name)
                .ToListAsync();

            var usersDto = users.Select(u => new UserDTO
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Role = u.Role,
                Department = u.Department,
                StudentId = u.StudentId,
                CreatedAt = u.CreatedAt,
                IsActive = u.IsActive
            }).ToList();

            return Ok(usersDto);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            var userDto = new UserDTO
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                Department = user.Department,
                StudentId = user.StudentId,
                CreatedAt = user.CreatedAt,
                IsActive = user.IsActive
            };

            return Ok(userDto);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] RegisterDTO registerDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (await _context.Users.AnyAsync(u => u.Email == registerDto.Email))
                return BadRequest(new { message = "Email already exists" });

            var user = new User
            {
                Name = registerDto.Name,
                Email = registerDto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                Role = registerDto.Role,
                Department = registerDto.Department,
                StudentId = registerDto.StudentId,
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var userDto = new UserDTO
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                Department = user.Department,
                StudentId = user.StudentId,
                CreatedAt = user.CreatedAt,
                IsActive = user.IsActive
            };

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, userDto);
        }

        [HttpPost("bulk")]
        public async Task<IActionResult> BulkCreateUsers([FromBody] List<RegisterDTO> usersDto)
        {
            var errors = new List<string>();
            var created = 0;

            foreach (var userDto in usersDto)
            {
                if (await _context.Users.AnyAsync(u => u.Email == userDto.Email))
                {
                    errors.Add($"Email {userDto.Email} already exists");
                    continue;
                }

                var user = new User
                {
                    Name = userDto.Name,
                    Email = userDto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(userDto.Password),
                    Role = userDto.Role,
                    Department = userDto.Department,
                    StudentId = userDto.StudentId,
                    IsActive = true
                };

                _context.Users.Add(user);
                created++;
            }

            await _context.SaveChangesAsync();

            return Ok(new { created, errors });
        }

        [HttpPost("bulk-file")]
        [RequestSizeLimit(10_000_000)]
        public async Task<IActionResult> BulkCreateUsersFromFile([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file uploaded" });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".csv")
            {
                return BadRequest(new { message = "Only CSV files are supported at the moment" });
            }

            var created = new List<string>();
            var errors = new List<string>();

            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);

            // Read header
            var headerLine = await reader.ReadLineAsync();
            if (headerLine == null)
                return BadRequest(new { message = "Empty file" });

            var headers = headerLine.Split(',').Select(h => h.Trim().ToLowerInvariant()).ToArray();
            int idxName = Array.IndexOf(headers, "name");
            int idxEmail = Array.IndexOf(headers, "email");
            int idxRole = Array.IndexOf(headers, "role");
            int idxDepartment = Array.IndexOf(headers, "department");
            int idxStudentId = Array.IndexOf(headers, "studentid");
            int idxPassword = Array.IndexOf(headers, "password");

            if (idxName < 0 || idxEmail < 0)
                return BadRequest(new { message = "CSV must contain at least 'name' and 'email' headers" });

            var newUsers = new List<User>();

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = SplitCsvLine(line);
                string name = GetValue(cols, idxName);
                string email = GetValue(cols, idxEmail).ToLowerInvariant();
                string role = string.IsNullOrWhiteSpace(GetValue(cols, idxRole)) ? "Attendee" : GetValue(cols, idxRole);
                string department = GetValue(cols, idxDepartment);
                string studentId = GetValue(cols, idxStudentId);
                string password = string.IsNullOrWhiteSpace(GetValue(cols, idxPassword)) ? "Evenzaa@123" : GetValue(cols, idxPassword);

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
                {
                    errors.Add($"Missing required fields for line: '{line}'");
                    continue;
                }

                if (await _context.Users.AnyAsync(u => u.Email == email) || newUsers.Any(u => u.Email == email))
                {
                    errors.Add($"Duplicate email: {email}");
                    continue;
                }

                var user = new User
                {
                    Name = name,
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    Role = string.IsNullOrEmpty(role) ? "Attendee" : role,
                    Department = string.IsNullOrEmpty(department) ? null : department,
                    StudentId = string.IsNullOrEmpty(studentId) ? null : studentId,
                    IsActive = true
                };
                newUsers.Add(user);
                created.Add(email);
            }

            if (newUsers.Count > 0)
            {
                _context.Users.AddRange(newUsers);
                await _context.SaveChangesAsync();
            }

            // Build CSV log
            var logLines = new List<string> { "email,status,message" };
            foreach (var email in created)
            {
                logLines.Add($"{EscapeCsv(email)},Success,Created");
            }
            foreach (var err in errors)
            {
                // Try to extract email, else leave empty
                var parts = err.StartsWith("Duplicate email: ") ? new[] { err.Replace("Duplicate email: ", string.Empty), "Duplicate" } : new[] { string.Empty, err };
                var emailVal = parts[0];
                var message = parts.Length > 1 ? parts[1] : err;
                logLines.Add($"{EscapeCsv(emailVal)},Failed,{EscapeCsv(message)}");
            }

            var logContent = string.Join("\n", logLines);
            var logBytes = System.Text.Encoding.UTF8.GetBytes(logContent);
            var fileName = $"user-import-log-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
            return File(logBytes, "text/csv", fileName);
        }

        // Simple CSV splitter that supports quoted values with commas
        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var current = new System.Text.StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++; // skip escaped quote
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
            result.Add(current.ToString());
            return result.Select(s => s.Trim()).ToArray();
        }

        private static string GetValue(string[] cols, int index)
        {
            if (index < 0 || index >= cols.Length) return string.Empty;
            return cols[index]?.Trim() ?? string.Empty;
        }

        private static string EscapeCsv(string value)
        {
            if (value == null) return string.Empty;
            bool mustQuote = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
            if (!mustQuote) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDTO updateDto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            if (updateDto.Email != user.Email && await _context.Users.AnyAsync(u => u.Email == updateDto.Email))
                return BadRequest(new { message = "Email already exists" });

            user.Name = updateDto.Name;
            user.Email = updateDto.Email;
            if (!string.IsNullOrEmpty(updateDto.Password))
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(updateDto.Password);
            user.Role = updateDto.Role;
            user.Department = updateDto.Department;
            user.StudentId = updateDto.StudentId;

            await _context.SaveChangesAsync();

            var userDto = new UserDTO
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                Department = user.Department,
                StudentId = user.StudentId,
                CreatedAt = user.CreatedAt,
                IsActive = user.IsActive
            };

            return Ok(userDto);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == currentUserId)
                return BadRequest(new { message = "Cannot delete your own account" });

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            // Prevent deleting organizer that still owns events (FK is Restrict)
            var hasOrganizedEvents = await _context.Events.AnyAsync(e => e.OrganizerId == id);
            if (hasOrganizedEvents)
            {
                return BadRequest(new { message = "Cannot delete organizer with existing events. Reassign or delete their events first." });
            }

            // Clean related data
            var tokens = _context.PasswordResetTokens.Where(t => t.UserId == id);
            _context.PasswordResetTokens.RemoveRange(tokens);

            // OTPs are stored by email
            var otps = _context.OtpVerifications.Where(o => o.Email == user.Email);
            _context.OtpVerifications.RemoveRange(otps);

            // Notifications directly tied to this user (others targeted by role remain)
            var notifications = _context.Notifications.Where(n => n.UserId == id);
            _context.Notifications.RemoveRange(notifications);

            // Registrations will cascade due to FK OnDelete(Cascade)

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("analytics")]
        public async Task<IActionResult> GetAnalytics()
        {
            var totalUsers = await _context.Users.CountAsync(u => u.IsActive);
            var totalAttendees = await _context.Users.CountAsync(u => u.Role == "Attendee" && u.IsActive);
            var totalOrganizers = await _context.Users.CountAsync(u => u.Role == "Organizer" && u.IsActive);
            var totalEvents = await _context.Events.CountAsync();
            var totalRegistrations = await _context.Registrations.CountAsync();

            return Ok(new
            {
                totalUsers,
                totalAttendees,
                totalOrganizers,
                totalEvents,
                totalRegistrations
            });
        }
    }
}

