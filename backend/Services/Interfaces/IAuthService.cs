using backend.DTOs;

namespace backend.Services.Interfaces;

public interface IAuthService
{
    Task<UserResponseDto> RegisterAsync(RegisterRequestDto dto);

    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);

}

