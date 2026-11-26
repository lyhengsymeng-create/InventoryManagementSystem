
namespace backend.Models;

public class User
{
    public int Id { get; set; }

    public string FullName { get; set; }= string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = UserRoles.STAFF;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }


}

public static class UserRoles
{
    public const string ADMIN = "ADMIN";
    public const string MANAGER = "MANAGER";
    public const string STAFF = "STAFF";

    public static bool Invalid(string? role)
    {
        return role is ADMIN or MANAGER or STAFF;
    }

}
