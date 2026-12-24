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
}
