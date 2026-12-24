using System.Security.Cryptography;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;

namespace UserService.Core.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILoginCodeRepository _loginCodeRepository;
    private readonly IEmailService _emailService;

    public UserService(
        IUserRepository repository,
        IPasswordHasher passwordHasher,
        ILoginCodeRepository loginCodeRepository,
        IEmailService emailService)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _loginCodeRepository = loginCodeRepository;
        _emailService = emailService;
    }

    public async Task<UserResponseDto> CreateUserAsync(UserDto dto)
    {
        var identifier = LoginIdentifier.Parse(dto.Identifier)
            ?? throw new ArgumentException("Enter a valid email address or phone number.");

        // Sign-in is by email or phone, so a username is optional. The column is required and unique,
        // so make one up when none is given.
        var username = string.IsNullOrWhiteSpace(dto.Username) ? Guid.NewGuid().ToString("N") : dto.Username;

        if (await _repository.ExistsByUsernameAsync(username))
            throw new InvalidOperationException($"Username '{dto.Username}' is already taken.");

        if (identifier.Email is not null && await _repository.ExistsByEmailAsync(identifier.Email))
            throw new InvalidOperationException($"Email '{identifier.Email}' is already registered.");

        if (identifier.PhoneNumber is not null && await _repository.ExistsByPhoneNumberAsync(identifier.PhoneNumber))
            throw new InvalidOperationException("That phone number is already registered.");

        var now = DateTime.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = identifier.Email,
            PhoneNumber = identifier.PhoneNumber,
            PasswordHash = _passwordHasher.Hash(dto.Password!),
            FirstName = dto.FirstName!,
            LastName = dto.LastName!,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await _repository.CreateAsync(user);
        return MapToResponse(created);
    }

    public async Task<UserResponseDto> UpdateUserAsync(Guid id, UserDto dto)
    {
        var user = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"User with id '{id}' not found.");

        if (dto.Email is not null && dto.Email != user.Email)
        {
            if (await _repository.ExistsByEmailAsync(dto.Email))
                throw new InvalidOperationException($"Email '{dto.Email}' is already registered.");
            user.Email = dto.Email;
        }

        if (dto.HouseholdSize is not null)
            user.HouseholdSize = dto.HouseholdSize;

        if (dto.FirstName is not null)
            user.FirstName = dto.FirstName;

        if (dto.LastName is not null)
            user.LastName = dto.LastName;

        user.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(user);
        return MapToResponse(updated);
    }

    public async Task ChangePasswordAsync(Guid id, ChangePasswordDto dto)
    {
        var user = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"User with id '{id}' not found.");

        if (!_passwordHasher.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = _passwordHasher.Hash(dto.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(user);
    }

    public async Task MarkTutorialSeenAsync(Guid id)
    {
        var user = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"User with id '{id}' not found.");
        if (user.TutorialSeenAt is not null) return;

        user.TutorialSeenAt = DateTime.UtcNow;
        await _repository.UpdateAsync(user);
    }

    public async Task<UserResponseDto?> GetUserAsync(Guid id)
    {
        var user = await _repository.GetByIdAsync(id);
        return user is null ? null : MapToResponse(user);
    }

    public async Task<UserResponseDto> SignInAsync(SignInDto dto)
    {
        var identifier = LoginIdentifier.Parse(dto.Identifier);
        var user = identifier switch
        {
            { Email: { } email } => await _repository.GetByEmailAsync(email),
            { PhoneNumber: { } phone } => await _repository.GetByPhoneNumberAsync(phone),
            _ => null
        };

        if (user is null || !_passwordHasher.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email, phone number or password.");

        return MapToResponse(user);
    }

    public async Task InitiateSignInAsync(SignInDto dto)
    {
        var user = await _repository.GetByEmailAsync(dto.Identifier);

        if (user is null || !_passwordHasher.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var now = DateTime.UtcNow;

        await _loginCodeRepository.CreateAsync(new LoginCode
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Code = code,
            ExpiresAt = now.AddMinutes(10),
            Used = false,
            CreatedAt = now
        });

        await _emailService.SendLoginCodeAsync(user.Email!, user.FirstName, code);
    }

    public async Task<UserResponseDto> VerifySignInAsync(VerifyLoginCodeDto dto)
    {
        var user = await _repository.GetByEmailAsync(dto.Email)
            ?? throw new UnauthorizedAccessException("Invalid email or code.");

        var loginCode = await _loginCodeRepository.GetActiveAsync(user.Id, dto.Code)
            ?? throw new UnauthorizedAccessException("Invalid or expired verification code.");

        loginCode.Used = true;
        await _loginCodeRepository.UpdateAsync(loginCode);

        return MapToResponse(user);
    }

    private static UserResponseDto MapToResponse(User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        HouseholdSize = user.HouseholdSize,
        TutorialSeenAt = user.TutorialSeenAt,
        FirstName = user.FirstName,
        LastName = user.LastName,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
