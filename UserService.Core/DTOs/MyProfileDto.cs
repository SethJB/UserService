using System.ComponentModel.DataAnnotations;

namespace UserService.Core.DTOs;

/// <summary>
/// The signed-in user's own profile. Saving replaces every text field, so a blank one is cleared,
/// and any part of the address may be left out.
/// </summary>
public class MyProfileDto
{
    [MaxLength(100)]
    public string? DisplayName { get; set; }

    [MaxLength(500)]
    public string? Bio { get; set; }

    [MaxLength(200)]
    public string? AddressLine1 { get; set; }

    [MaxLength(200)]
    public string? AddressLine2 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }

    /// <summary>Address of the picture. Set by uploading one, ignored when saving.</summary>
    public string? Avatar { get; set; }
}
