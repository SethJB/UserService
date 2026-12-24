namespace UserService.Core.Models;

public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    // An account has an email address, a phone number or both.
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    /// <summary>How many people this user cooks for. Null until they say.</summary>
    public int? HouseholdSize { get; set; }
    /// <summary>When this user was first shown the walkthrough. Null until then.</summary>
    public DateTime? TutorialSeenAt { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
