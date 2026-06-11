using System.ComponentModel.DataAnnotations;

namespace UserService.Core.DTOs;

public class UserDto
{
    [MinLength(3)]
    public string? Username { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    [MinLength(8)]
    public string? Password { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }
}
