
using backend.Models;
using backend.DTOs;
namespace backend.Services.Interfaces;

public interface IJwtTokenService
{
    LoginResponseDto GenerateToken(User user);
}
