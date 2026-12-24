using FluentAssertions;
using Moq;
using UserService.Core.DTOs;
using UserService.Core.Email;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Core.Services;

namespace UserService.Tests.Unit.Services;

public class SignInAndHashingTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IEmailService> _email = new();

    private Core.Services.UserService Service => new(_users.Object, _hasher.Object, new Mock<ILoginCodeRepository>().Object, _email.Object);

    [Fact]
    public async Task SignIn_with_the_right_password_returns_the_user_without_sending_email()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "a@example.test", PasswordHash = "hash" };
        _users.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("test-password", "hash")).Returns(true);

        var result = await Service.SignInAsync(new SignInDto { Identifier = user.Email, Password = "test-password" });

        result.Id.Should().Be(user.Id);
        _email.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SignIn_rejects_unknown_user_or_wrong_password(bool userExists)
    {
        _users.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync(userExists ? new User() : null);

        var act = () => Service.SignInAsync(new SignInDto { Identifier = "a@example.test", Password = "wrong" });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public void Hasher_salts_and_verifies()
    {
        var hasher = new BcryptPasswordHasher();

        var first = hasher.Hash("test-password");

        first.Should().NotBe("test-password").And.NotBe(hasher.Hash("test-password"));
        hasher.Verify("test-password", first).Should().BeTrue();
        hasher.Verify("other", first).Should().BeFalse();
    }

    [Fact]
    public void Login_code_email_contains_name_and_code()
    {
        LoginCodeEmailTemplate.BuildSubject().Should().NotBeEmpty();
        LoginCodeEmailTemplate.BuildBody("Sam", "012345").Should().Contain("Sam").And.Contain("012345");
    }
}
