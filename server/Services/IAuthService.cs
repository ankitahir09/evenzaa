using EventManagementAPI.DTOs;

namespace EventManagementAPI.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDTO?> LoginAsync(LoginDTO loginDto);
        Task<UserDTO?> RegisterAsync(RegisterDTO registerDto);
        string GenerateJwtToken(UserDTO user);
    }
}

