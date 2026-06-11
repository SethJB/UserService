using System.ComponentModel.DataAnnotations;

namespace UserService.Core.DTOs;

public class UserProfileDto
{
    [Required]
    public Guid UserId { get; set; }

    [MinLength(1)]
    [MaxLength(100)]
    public string? DisplayName { get; set; }

    [MaxLength(500)]
    public string? Bio { get; set; }

    public LocationDto? Location { get; set; }
}
