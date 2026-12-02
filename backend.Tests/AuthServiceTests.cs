
using backend.DTOs;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace backend.Tests;

public class AuthServiceTests
{
    private readonly FakeUserRepository _repository;
    private readonly FakePasswordHasher _passwordHasher;
    private readonly FakeJwtTokenService _jwtTokenService;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _repository = new FakeUserRepository();
        _passwordHasher = new FakePasswordHasher();
        _jwtTokenService = new FakeJwtTokenService();

        _service = new AuthService(
            _repository,
            _passwordHasher,
            _jwtTokenService);
    }

   //test register 
    [Fact]
    public async Task RegisterAsync_ValidData_CreatesStaffUser()
    {
        var dto = new RegisterRequestDto
        {
            FullName = "Lymeng",
            Email = "Lymeng@EXAMPLE.COM ",
            Password = "Pass word1"
        };

        var result = await _service.RegisterAsync(dto);

        Assert.Equal(1, result.Id);
        Assert.Equal("Lymeng", result.FullName);
        Assert.Equal("lymeng@example.com", result.Email);
        Assert.Equal(UserRoles.STAFF, result.Role);
        Assert.True(result.IsActive);

        Assert.Single(_repository.Users);
        Assert.Equal(1, _repository.SaveChangesCount);

        var savedUser = _repository.Users[0];

        Assert.Equal("HASHED:Pass word1", savedUser.PasswordHash);
        Assert.NotEqual(dto.Password, savedUser.PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsException()
    {
        _repository.Users.Add(new User
        {
            Id = 1,
            FullName = "Existing User",
            Email = "lymeng@example.com",
            PasswordHash = "existing-hash",
            Role = UserRoles.STAFF
        });

        var dto = new RegisterRequestDto
        {
            FullName = "New User",
            Email = " LYMENG@EXAMPLE.COM ",
            Password = "Password123"
        };

        await Assert.ThrowsAsync<DuplicateEmailException>(
            () => _service.RegisterAsync(dto));

        Assert.Single(_repository.Users);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task RegisterAsync_NullDto_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.RegisterAsync(null!));

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("        ")]
    public async Task RegisterAsync_InvalidPassword_ThrowsException(
        string password)
    {
        var dto = new RegisterRequestDto
        {
            FullName = "Lymeng",
            Email = "lymeng@example.com",
            Password = password
        };

        await Assert.ThrowsAsync<InvalidRegistrationException>(
            () => _service.RegisterAsync(dto));

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task RegisterAsync_InvalidEmail_ThrowsException()
    {
        var dto = new RegisterRequestDto
        {
            FullName = "Lymeng",
            Email = "invalid-email",
            Password = "Password123"
        };

        await Assert.ThrowsAsync<InvalidRegistrationException>(
            () => _service.RegisterAsync(dto));

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public async Task RegisterAsync_InvalidFullName_ThrowsException(
        string fullName)
    {
        var dto = new RegisterRequestDto
        {
            FullName = fullName,
            Email = "lymeng@example.com",
            Password = "Password123"
        };

        await Assert.ThrowsAsync<InvalidRegistrationException>(
            () => _service.RegisterAsync(dto));

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    
    // login tests
    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsToken()
    {
        // Arrange
        var user = CreateActiveUser();
        _repository.Users.Add(user);

        var dto = new LoginRequestDto
        {
            Email = "  LYMENG@EXAMPLE.COM  ",
            Password = "Password123"
        };

        // Act
        var result = await _service.LoginAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("test-access-token", result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);

        Assert.NotNull(result.User);
        Assert.Equal(user.Id, result.User.Id);
        Assert.Equal(user.FullName, result.User.FullName);
        Assert.Equal(user.Email, result.User.Email);
        Assert.Equal(user.Role, result.User.Role);
        Assert.True(result.User.IsActive);

        // Verify JWT generation
        Assert.Equal(1, _jwtTokenService.CallCount);

        // Verify correct user was passed to JWT service
        Assert.NotNull(_jwtTokenService.LastUser);
        Assert.Equal(user.Id, _jwtTokenService.LastUser.Id);
        Assert.Equal(user.Role, _jwtTokenService.LastUser.Role);
        Assert.True(_jwtTokenService.LastUser.IsActive);
    }

    [Fact]
    public async Task LoginAsync_InvalidPassword_ThrowsException()
    {
        // Arrange
        _repository.Users.Add(CreateActiveUser());

        var dto = new LoginRequestDto
        {
            Email = "lymeng@example.com",
            Password = "WrongPassword123"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(dto));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsException()
    {
        // Arrange
        var dto = new LoginRequestDto
        {
            Email = "unknown@example.com",
            Password = "Password123"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(dto));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

    [Fact]
    public async Task LoginAsync_InactiveUser_ThrowsException()
    {
        // Arrange
        var user = CreateActiveUser();
        user.IsActive = false;

        _repository.Users.Add(user);

        var dto = new LoginRequestDto
        {
            Email = "lymeng@example.com",
            Password = "Password123"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(dto));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

    [Theory]
    [InlineData("", "Password123")]
    [InlineData("   ", "Password123")]
    [InlineData("lymeng@example.com", "")]
    [InlineData("lymeng@example.com", "   ")]
    public async Task LoginAsync_InvalidInput_ThrowsException(
        string email,
        string password)
    {
        // Arrange
        var dto = new LoginRequestDto
        {
            Email = email,
            Password = password
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(dto));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

    [Fact]
    public async Task LoginAsync_EmailExceedsMaximumLength_ThrowsException()
    {
        var dto = new LoginRequestDto
        {
            Email = new string('a', 257),
            Password = "Password123"
        };

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(dto));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

    [Fact]
    public async Task LoginAsync_PasswordExceedsMaximumLength_ThrowsException()
    {
        var dto = new LoginRequestDto
        {
            Email = "lymeng@example.com",
            Password = new string('a', 101)
        };

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(dto));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

    [Fact]
    public async Task LoginAsync_NullDto_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.LoginAsync(null!));

        Assert.Equal(0, _jwtTokenService.CallCount);
        Assert.Null(_jwtTokenService.LastUser);
    }

 // TEST HELPERS
    private User CreateActiveUser()
    {
        var user = new User
        {
            Id = 1,
            FullName = "Lymeng",
            Email = "lymeng@example.com",
            Role = UserRoles.STAFF,
            IsActive = true
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            "Password123");

        return user;
    }
}

// FAKE USER REPOSITORY
internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public int SaveChangesCount { get; private set; }

    public Task<User?> GetByNormalizedEmailAsync(string email)
    {
        var user = Users.FirstOrDefault(u =>
            u.Email.Trim().Equals(
                email.Trim(),
                StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(user);
    }

    public Task AddAsync(User user)
    {
        Users.Add(user);

        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync()
    {
        SaveChangesCount++;

        var nextId = Users.Count == 0
            ? 1
            : Users.Max(u => u.Id) + 1;

        foreach (var user in Users.Where(u => u.Id == 0))
        {
            user.Id = nextId++;
        }

        return Task.FromResult(1);
    }
}

// FAKE PASSWORD HASHER
internal sealed class FakePasswordHasher : IPasswordHasher<User>
{
    public string HashPassword(User user, string password)
    {
        return $"HASHED:{password}";
    }

    public PasswordVerificationResult VerifyHashedPassword(
        User user,
        string hashedPassword,
        string providedPassword)
    {
        return hashedPassword == $"HASHED:{providedPassword}"
            ? PasswordVerificationResult.Success
            : PasswordVerificationResult.Failed;
    }
}

// FAKE JWT TOKEN SERVICE

internal sealed class FakeJwtTokenService : IJwtTokenService
{
    public int CallCount { get; private set; }

    public User? LastUser { get; private set; }

    public LoginResponseDto GenerateToken(User user)
    {
        CallCount++;
        LastUser = user;

        return new LoginResponseDto
        {
            AccessToken = "test-access-token",
            TokenType = "Bearer",
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30),
            User = new UserResponseDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                CreatedAtUtc = user.CreatedAtUtc
            }
        };
    }
}
