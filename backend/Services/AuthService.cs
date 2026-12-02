
using System.ComponentModel.DataAnnotations;
using backend.DTOs;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Services;

public class AuthService : IAuthService
{
    private const string NormalizedEmailIndex =
        "IX_Users_NormalizedEmail";

    private readonly IUserRepository _repository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        IUserRepository repository,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

   

    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // 1. Normalize Email
        string normalizedEmail =
            dto.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        // Do not trim passwords
        string password = dto.Password ?? string.Empty;

        // 2. Validate Input
        if (string.IsNullOrWhiteSpace(normalizedEmail) ||
            normalizedEmail.Length > 256 ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length > 100)
        {
            throw new InvalidCredentialsException();
        }

        // 3. Find User
        var user = await _repository.GetByNormalizedEmailAsync(
            normalizedEmail);

        // 4. Reject Missing or Inactive Accounts
        if (user is null || !user.IsActive)
        {
            throw new InvalidCredentialsException();
        }

        // 5. Verify Password
        var verificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new InvalidCredentialsException();
        }

        // 6. Generate JWT Token
        return _jwtTokenService.GenerateToken(user);
    }

    // users  RegisterAsync 
    public async Task<UserResponseDto> RegisterAsync(
        RegisterRequestDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // 1. Validate Full Name
        string fullName = dto.FullName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(fullName) ||
            fullName.Length < 2 ||
            fullName.Length > 100)
        {
            throw new InvalidRegistrationException(
                "Full name must contain between 2 and 100 characters.");
        }

        // 2. Normalize Email
        string normalizedEmail =
            dto.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedEmail) ||
            normalizedEmail.Length > 256 ||
            !new EmailAddressAttribute().IsValid(normalizedEmail))
        {
            throw new InvalidRegistrationException(
                "A valid email address is required.");
        }

        // 3. Validate Password
        string password = dto.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 8 ||
            password.Length > 100)
        {
            throw new InvalidRegistrationException(
                "Password must contain between 8 and 100 characters and cannot be whitespace only.");
        }

        // 4. Check Duplicate Email
        var existingUser =
            await _repository.GetByNormalizedEmailAsync(
                normalizedEmail);

        if (existingUser is not null)
        {
            throw new DuplicateEmailException();
        }

        // 5. Create User
        // Public registration always assigns STAFF role.
        var user = new User
        {
            FullName = fullName,
            Email = normalizedEmail,
            Role = UserRoles.STAFF,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        // 6. Hash Password
        user.PasswordHash =
            _passwordHasher.HashPassword(user, password);

        // 7. Save User Safely
        await _repository.AddAsync(user);

        await SaveChangesSafelyAsync();

        // 8. Return Safe User Response
        return MapToResponse(user);
    }


    private async Task SaveChangesSafelyAsync()
    {
        try
        {
            await _repository.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException postgresException
                  && postgresException.SqlState ==
                     PostgresErrorCodes.UniqueViolation
                  && postgresException.ConstraintName ==
                     NormalizedEmailIndex)
        {
            throw new DuplicateEmailException();
        }
    }
     // user response 

    private static UserResponseDto MapToResponse(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc
        };
    }
}
