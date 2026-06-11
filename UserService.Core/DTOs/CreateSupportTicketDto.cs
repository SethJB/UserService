using System.ComponentModel.DataAnnotations;

namespace UserService.Core.DTOs;

public class CreateSupportTicketDto
{
    [Required]
    [MaxLength(50)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string UserEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string UserFirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string UserLastName { get; set; } = string.Empty;
}
