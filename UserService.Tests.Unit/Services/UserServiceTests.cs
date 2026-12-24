using FluentAssertions;
using Moq;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;

namespace UserService.Tests.Unit.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _repositoryMock;
    private readonly Mock<IPasswordHasher> _hasherMock;
    private readonly Mock<ILoginCodeRepository> _loginCodeRepositoryMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly Core.Services.UserService _sut;

    public UserServiceTests()
    {
        _repositoryMock = new Mock<IUserRepository>();
        _hasherMock = new Mock<IPasswordHasher>();
        _loginCodeRepositoryMock = new Mock<ILoginCodeRepository>();
        _emailServiceMock = new Mock<IEmailService>();
        _sut = new Core.Services.UserService(
            _repositoryMock.Object,
            _hasherMock.Object,
            _loginCodeRepositoryMock.Object,
            _emailServiceMock.Object);
    }

    // --- CreateUserAsync ---

    [Fact]
    public async Task CreateUserAsync_ValidDto_ReturnsCreatedUser()
    {
        var dto = new UserDto
        {
            Username = "johndoe",
            Identifier = "john@example.com",
            Password = "P@ssword1",
            FirstName = "John",
            LastName = "Doe"
        };

        _repositoryMock.Setup(r => r.ExistsByUsernameAsync(dto.Username!)).ReturnsAsync(false);
        _repositoryMock.Setup(r => r.ExistsByEmailAsync(dto.Identifier!)).ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash(dto.Password!)).Returns("hashed_password");
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<User>()))
            .ReturnsAsync((User u) => u);

        var result = await _sut.CreateUserAsync(dto);

        result.Should().NotBeNull();
        result.Username.Should().Be(dto.Username);
        result.Email.Should().Be(dto.Identifier);
        result.FirstName.Should().Be(dto.FirstName);
        result.LastName.Should().Be(dto.LastName);
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateUserAsync_without_a_username_makes_a_different_one_each_time()
    {
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);
        UserDto Sam(string email) => new() { Identifier = email, Password = "P@ssword1", FirstName = "Sam", LastName = "Lee" };

        var first = await _sut.CreateUserAsync(Sam("one@example.com"));
        var second = await _sut.CreateUserAsync(Sam("two@example.com"));

        first.Username.Should().NotBeNullOrWhiteSpace().And.NotBe(second.Username);
    }

    [Fact]
    public async Task MarkTutorialSeenAsync_keeps_the_first_time()
    {
        var user = new User { Id = Guid.NewGuid() };
        _repositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        await _sut.MarkTutorialSeenAsync(user.Id);
        var first = user.TutorialSeenAt;
        await _sut.MarkTutorialSeenAsync(user.Id);

        first.Should().NotBeNull();
        user.TutorialSeenAt.Should().Be(first);
        _repositoryMock.Verify(r => r.UpdateAsync(user), Times.Once);
    }

    [Fact]
    public async Task UpdateUserAsync_saves_the_household_size_and_leaves_the_rest()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "a@e.com", FirstName = "A", LastName = "B" };
        _repositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _repositoryMock.Setup(r => r.UpdateAsync(user)).ReturnsAsync(user);

        var result = await _sut.UpdateUserAsync(user.Id, new UserDto { HouseholdSize = 4 });

        (result.HouseholdSize, result.Email, result.FirstName).Should().Be((4, "a@e.com", "A"));
    }

    [Fact]
    public async Task CreateUserAsync_DuplicateUsername_ThrowsInvalidOperationException()
    {
        var dto = new UserDto { Username = "taken", Identifier = "new@example.com", Password = "P@ssword1", FirstName = "A", LastName = "B" };
        _repositoryMock.Setup(r => r.ExistsByUsernameAsync(dto.Username!)).ReturnsAsync(true);

        await _sut.Invoking(s => s.CreateUserAsync(dto))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*taken*");
    }

    [Fact]
    public async Task CreateUserAsync_DuplicateEmail_ThrowsInvalidOperationException()
    {
        var dto = new UserDto { Username = "newuser", Identifier = "used@example.com", Password = "P@ssword1", FirstName = "A", LastName = "B" };
        _repositoryMock.Setup(r => r.ExistsByUsernameAsync(dto.Username!)).ReturnsAsync(false);
        _repositoryMock.Setup(r => r.ExistsByEmailAsync(dto.Identifier!)).ReturnsAsync(true);

        await _sut.Invoking(s => s.CreateUserAsync(dto))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*used@example.com*");
    }

    [Fact]
    public async Task CreateUserAsync_HashesPassword()
    {
        var dto = new UserDto { Username = "u", Identifier = "e@e.com", Password = "secret123", FirstName = "F", LastName = "L" };
        _repositoryMock.Setup(r => r.ExistsByUsernameAsync(It.IsAny<string>())).ReturnsAsync(false);
        _repositoryMock.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash("secret123")).Returns("hashed");
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);

        await _sut.CreateUserAsync(dto);

        _repositoryMock.Verify(r => r.CreateAsync(
            It.Is<User>(u => u.PasswordHash == "hashed")), Times.Once);
    }

    // --- UpdateUserAsync ---

    [Fact]
    public async Task UpdateUserAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

        await _sut.Invoking(s => s.UpdateUserAsync(Guid.NewGuid(), new UserDto()))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task UpdateUserAsync_UpdatesFields()
    {
        var id = Guid.NewGuid();
        var existing = new User { Id = id, Username = "u", Email = "old@e.com", FirstName = "Old", LastName = "Name", PasswordHash = "h", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        _repositoryMock.Setup(r => r.ExistsByEmailAsync("new@e.com")).ReturnsAsync(false);
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);

        var dto = new UserDto { Email = "new@e.com", FirstName = "New", LastName = "Person" };
        var result = await _sut.UpdateUserAsync(id, dto);

        result.Email.Should().Be("new@e.com");
        result.FirstName.Should().Be("New");
        result.LastName.Should().Be("Person");
    }

    [Fact]
    public async Task UpdateUserAsync_EmailAlreadyTaken_ThrowsInvalidOperationException()
    {
        var id = Guid.NewGuid();
        var existing = new User { Id = id, Email = "mine@e.com", Username = "u", PasswordHash = "h", FirstName = "F", LastName = "L" };
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        _repositoryMock.Setup(r => r.ExistsByEmailAsync("taken@e.com")).ReturnsAsync(true);

        await _sut.Invoking(s => s.UpdateUserAsync(id, new UserDto { Email = "taken@e.com" }))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    // --- ChangePasswordAsync ---

    [Fact]
    public async Task ChangePasswordAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

        await _sut.Invoking(s => s.ChangePasswordAsync(Guid.NewGuid(), new ChangePasswordDto { CurrentPassword = "a", NewPassword = "b" }))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsUnauthorizedAccessException()
    {
        var id = Guid.NewGuid();
        var user = new User { Id = id, PasswordHash = "correct_hash", Username = "u", Email = "e@e.com", FirstName = "F", LastName = "L" };
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify("wrong", "correct_hash")).Returns(false);

        await _sut.Invoking(s => s.ChangePasswordAsync(id, new ChangePasswordDto { CurrentPassword = "wrong", NewPassword = "newpass123" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task ChangePasswordAsync_ValidCurrentPassword_UpdatesHash()
    {
        var id = Guid.NewGuid();
        var user = new User { Id = id, PasswordHash = "old_hash", Username = "u", Email = "e@e.com", FirstName = "F", LastName = "L" };
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify("correct", "old_hash")).Returns(true);
        _hasherMock.Setup(h => h.Hash("newpass123")).Returns("new_hash");
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);

        await _sut.ChangePasswordAsync(id, new ChangePasswordDto { CurrentPassword = "correct", NewPassword = "newpass123" });

        _repositoryMock.Verify(r => r.UpdateAsync(
            It.Is<User>(u => u.PasswordHash == "new_hash")), Times.Once);
    }

    // --- GetUserAsync ---

    [Fact]
    public async Task GetUserAsync_UserExists_ReturnsDto()
    {
        var id = Guid.NewGuid();
        var user = new User { Id = id, Username = "jane", Email = "jane@e.com", FirstName = "Jane", LastName = "Smith", PasswordHash = "h", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(user);

        var result = await _sut.GetUserAsync(id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(id);
        result.Username.Should().Be("jane");
    }

    [Fact]
    public async Task GetUserAsync_UserNotFound_ReturnsNull()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

        var result = await _sut.GetUserAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    // --- InitiateSignInAsync ---

    private static User SampleUser(string username = "johndoe", string email = "john@example.com") => new()
    {
        Id = Guid.NewGuid(),
        Username = username,
        Email = email,
        PasswordHash = "hashed_password",
        FirstName = "John",
        LastName = "Doe",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task InitiateSignInAsync_ValidCredentials_SendsEmailAndStoresCode()
    {
        var user = SampleUser();
        _repositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify("P@ssword123", user.PasswordHash)).Returns(true);
        _loginCodeRepositoryMock.Setup(r => r.CreateAsync(It.IsAny<LoginCode>()))
            .ReturnsAsync((LoginCode lc) => lc);

        await _sut.InitiateSignInAsync(new SignInDto { Identifier = user.Email, Password = "P@ssword123" });

        _loginCodeRepositoryMock.Verify(r => r.CreateAsync(
            It.Is<LoginCode>(lc => lc.UserId == user.Id && lc.Code.Length == 6 && !lc.Used)), Times.Once);
        _emailServiceMock.Verify(e => e.SendLoginCodeAsync(user.Email, user.FirstName, It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task InitiateSignInAsync_UserNotFound_ThrowsUnauthorizedAccessException()
    {
        _repositoryMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        await _sut.Invoking(s => s.InitiateSignInAsync(new SignInDto { Identifier = "ghost@example.com", Password = "any" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task InitiateSignInAsync_WrongPassword_ThrowsUnauthorizedAccessException()
    {
        var user = SampleUser();
        _repositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify(It.IsAny<string>(), user.PasswordHash)).Returns(false);

        await _sut.Invoking(s => s.InitiateSignInAsync(new SignInDto { Identifier = user.Email, Password = "WrongPass!" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task InitiateSignInAsync_LooksUpByEmail()
    {
        var user = SampleUser();
        _repositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify(It.IsAny<string>(), user.PasswordHash)).Returns(true);
        _loginCodeRepositoryMock.Setup(r => r.CreateAsync(It.IsAny<LoginCode>()))
            .ReturnsAsync((LoginCode lc) => lc);

        await _sut.InitiateSignInAsync(new SignInDto { Identifier = user.Email, Password = "P@ssword123" });

        _repositoryMock.Verify(r => r.GetByEmailAsync(user.Email), Times.Once);
        _repositoryMock.Verify(r => r.GetByUsernameAsync(It.IsAny<string>()), Times.Never);
    }

    // --- VerifySignInAsync ---

    [Fact]
    public async Task VerifySignInAsync_ValidCode_ReturnsUserResponse()
    {
        var user = SampleUser();
        var loginCode = new LoginCode { Id = Guid.NewGuid(), UserId = user.Id, Code = "123456", Used = false, ExpiresAt = DateTime.UtcNow.AddMinutes(5) };
        _repositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _loginCodeRepositoryMock.Setup(r => r.GetActiveAsync(user.Id, "123456")).ReturnsAsync(loginCode);

        var result = await _sut.VerifySignInAsync(new VerifyLoginCodeDto { Email = user.Email, Code = "123456" });

        result.Should().NotBeNull();
        result.Id.Should().Be(user.Id);
        result.Email.Should().Be(user.Email);
    }

    [Fact]
    public async Task VerifySignInAsync_ValidCode_MarksCodeAsUsed()
    {
        var user = SampleUser();
        var loginCode = new LoginCode { Id = Guid.NewGuid(), UserId = user.Id, Code = "123456", Used = false, ExpiresAt = DateTime.UtcNow.AddMinutes(5) };
        _repositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _loginCodeRepositoryMock.Setup(r => r.GetActiveAsync(user.Id, "123456")).ReturnsAsync(loginCode);

        await _sut.VerifySignInAsync(new VerifyLoginCodeDto { Email = user.Email, Code = "123456" });

        _loginCodeRepositoryMock.Verify(r => r.UpdateAsync(It.Is<LoginCode>(lc => lc.Used)), Times.Once);
    }

    [Fact]
    public async Task VerifySignInAsync_UserNotFound_ThrowsUnauthorizedAccessException()
    {
        _repositoryMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        await _sut.Invoking(s => s.VerifySignInAsync(new VerifyLoginCodeDto { Email = "ghost@example.com", Code = "123456" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task VerifySignInAsync_InvalidCode_ThrowsUnauthorizedAccessException()
    {
        var user = SampleUser();
        _repositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _loginCodeRepositoryMock.Setup(r => r.GetActiveAsync(user.Id, It.IsAny<string>())).ReturnsAsync((LoginCode?)null);

        await _sut.Invoking(s => s.VerifySignInAsync(new VerifyLoginCodeDto { Email = user.Email, Code = "000000" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
