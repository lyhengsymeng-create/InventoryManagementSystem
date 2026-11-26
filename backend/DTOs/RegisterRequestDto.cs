using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class RegisterRequestDto {

    [Required]
    [StringLength(100, MinimumLength = 2)]
     public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string Email {  get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password {  get; set; } = string.Empty;
}
