
using backend.DTOs;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.ComponentModel.DataAnnotations;

namespace backend.Services;

public class AuthService : IAuthService
{
    private const string NormalizedEmailIndex =
        "IX_Users_NormalizedEmail";

    private readonly IUserRepository _repository;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(
        IUserRepository repository,
        IPasswordHasher<User> passwordHasher)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserResponseDto> RegisterAsync(
        RegisterRequestDto dto)
    {
        // 1. Validate FullName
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

        // 4. Check duplicate email
        var existingUser =
            await _repository.GetByNormalizedEmailAsync(
                normalizedEmail);

        if (existingUser is not null)
        {
            throw new DuplicateEmailException();
        }

        // 5. Create User ( always can is STAFF)
        var user = new User
        {
            FullName = fullName,
            Email = normalizedEmail,
            Role = UserRoles.STAFF,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        // 6. Hash Password
        user.PasswordHash =  _passwordHasher.HashPassword(user, password);

        // 7. Save safely
        await _repository.AddAsync(user);

        await SaveChangesSafelyAsync();

        // 8. Return safe response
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
