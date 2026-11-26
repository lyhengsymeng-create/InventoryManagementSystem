using backend.DTOs;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]

public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public  AuthController (IAuthService authService)
    {
        _authService = authService;
    }
    // Post: api/auth/register  UserResponseDto
    [HttpPost("register")]
    public async Task<ActionResult<UserResponseDto>> Register(
        [FromBody] RegisterRequestDto dto)
    {
        var user = await _authService.RegisterAsync(dto);

        return StatusCode(
            StatusCodes.Status201Created, user);

    }

}