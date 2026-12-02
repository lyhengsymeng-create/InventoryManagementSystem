using System.ComponentModel.DataAnnotations;
namespace backend.DTOs;

public class LoginRequestDto
{
    [Required]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Password {  get; set; } = string.Empty;
}