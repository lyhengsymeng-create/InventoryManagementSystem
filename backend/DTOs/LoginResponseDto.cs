namespace backend.DTOs;

public class LoginResponseDto
{
    public string AccessToken {  get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAtUtc { get; set; }

    public UserResponseDto User { get; set; } = new();

}