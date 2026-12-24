using System.ComponentModel.DataAnnotations;

namespace UserService.Core.DTOs;

public class UserDto
{
    [MinLength(3)]
    public string? Username { get; set; }

    /// <summary>Email address or phone number. Used when registering.</summary>
    public string? Identifier { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    [MinLength(8)]
    public string? Password { get; set; }

    [Range(1, 20)]
    public int? HouseholdSize { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }
}
