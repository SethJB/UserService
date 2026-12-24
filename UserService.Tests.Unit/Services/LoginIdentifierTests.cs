using FluentAssertions;
using Moq;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Core.Services;

namespace UserService.Tests.Unit.Services;

public class LoginIdentifierTests
{
    [Theory]
    [InlineData("  sam@example.test ", "sam@example.test", null)]
    [InlineData("(614) 555-0134", null, "+16145550134")]
    [InlineData("614.555.0134", null, "+16145550134")]
    [InlineData("1 614 555 0134", null, "+16145550134")]
    [InlineData("+44 20 7946 0958", null, "+442079460958")]
    public void Tells_an_email_from_a_phone_number(string input, string? email, string? phone) =>
        LoginIdentifier.Parse(input).Should().Be(new LoginIdentifier(email, phone));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sam")]
    [InlineData("sam@nowhere")]
    [InlineData("two words@example.test")]
    [InlineData("555-0134")]
    [InlineData("014 555 0134")]
    [InlineData("614555013x")]
    public void Refuses_anything_else(string? input) => LoginIdentifier.Parse(input).Should().BeNull();

    private readonly Mock<IUserRepository> _repository = new();
    private readonly Mock<IPasswordHasher> _hasher = new();

    private Core.Services.UserService Service() =>
        new(_repository.Object, _hasher.Object, Mock.Of<ILoginCodeRepository>(), Mock.Of<IEmailService>());

    private static UserDto Register(string identifier) =>
        new() { Identifier = identifier, Password = "password1", FirstName = "Sam", LastName = "Lee" };

    [Theory]
    [InlineData("sam@example.test", "sam@example.test", null)]
    [InlineData("614-555-0134", null, "+16145550134")]
    public async Task Register_saves_it_in_the_matching_column(string input, string? email, string? phone)
    {
        _repository.Setup(r => r.CreateAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);

        var created = await Service().CreateUserAsync(Register(input));

        (created.Email, created.PhoneNumber).Should().Be((email, phone));
    }

    [Fact]
    public async Task Register_refuses_a_taken_number_however_it_is_typed()
    {
        _repository.Setup(r => r.ExistsByPhoneNumberAsync("+16145550134")).ReturnsAsync(true);

        await Service().Invoking(s => s.CreateUserAsync(Register("(614) 555 0134")))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*phone number*");
    }

    [Fact]
    public async Task Sign_in_by_phone_looks_up_the_phone_column()
    {
        _repository.Setup(r => r.GetByPhoneNumberAsync("+16145550134"))
            .ReturnsAsync(new User { Id = Guid.NewGuid(), PhoneNumber = "+16145550134", PasswordHash = "h" });
        _hasher.Setup(h => h.Verify("password1", "h")).Returns(true);

        var user = await Service().SignInAsync(new SignInDto { Identifier = "614 555 0134", Password = "password1" });

        user.PhoneNumber.Should().Be("+16145550134");
        _repository.Verify(r => r.GetByEmailAsync(It.IsAny<string>()), Times.Never);
    }
}
