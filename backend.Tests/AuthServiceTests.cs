
using backend.DTOs;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services;
using Microsoft.AspNetCore.Identity;

namespace backend.Tests;

public class AuthServiceTests
{
    private readonly FakeUserRepository _repository;
    private readonly FakePasswordHasher _passwordHasher;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _repository = new FakeUserRepository();
        _passwordHasher = new FakePasswordHasher();

        _service = new AuthService(
            _repository,
            _passwordHasher);
    }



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
}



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
