using System.ComponentModel.DataAnnotations;

namespace UserService.Core.DTOs;

public class SignInDto
{
    /// <summary>Email address or phone number.</summary>
    [Required]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
