using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UserService.Core.Models;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Repositories;

namespace UserService.Tests.Unit.Repositories;

// The in-memory provider checks query logic only, not unique indexes or Postgres behaviour.
public class RepositoryTests : IDisposable
{
    private readonly AppDbContext _db = new(
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public void Dispose() => _db.Dispose();

    private static User NewUser() => new()
    {
        Id = Guid.NewGuid(), Username = "sam", Email = "sam@example.test", PasswordHash = "h", FirstName = "S", LastName = "L"
    };

    [Fact]
    public async Task User_can_be_found_updated_and_checked()
    {
        var repo = new UserRepository(_db);
        var user = await repo.CreateAsync(NewUser());

        (await repo.GetByIdAsync(user.Id)).Should().NotBeNull();
        (await repo.GetByUsernameAsync("sam")).Should().NotBeNull();
        (await repo.GetByEmailAsync("sam@example.test")).Should().NotBeNull();
        (await repo.ExistsByUsernameAsync("sam")).Should().BeTrue();
        (await repo.ExistsByEmailAsync("no@example.test")).Should().BeFalse();
        user.FirstName = "New";
        (await repo.UpdateAsync(user)).FirstName.Should().Be("New");
    }

    [Fact]
    public async Task Profile_can_be_found_and_updated()
    {
        var repo = new UserProfileRepository(_db);
        var profile = await repo.CreateAsync(new UserProfile { Id = Guid.NewGuid(), UserId = Guid.NewGuid() });

        (await repo.GetByIdAsync(profile.Id)).Should().NotBeNull();
        (await repo.GetByUserIdAsync(profile.UserId)).Should().NotBeNull();
        (await repo.ExistsByUserIdAsync(profile.UserId)).Should().BeTrue();
        profile.Bio = "hi";
        (await repo.UpdateAsync(profile)).Bio.Should().Be("hi");
    }

    [Fact]
    public async Task Tickets_are_found_and_listed_newest_first()
    {
        var repo = new SupportTicketRepository(_db);
        SupportTicket Ticket(string subject, int age, string email = "sam@example.test") => new()
        {
            Id = Guid.NewGuid(), Subject = subject, Description = "d", UserEmail = email,
            UserFirstName = "S", UserLastName = "L", CreatedAt = DateTime.UtcNow.AddDays(-age)
        };
        var old = await repo.CreateAsync(Ticket("old", 2));
        await repo.CreateAsync(Ticket("new", 0));
        await repo.CreateAsync(Ticket("other", 0, "x@example.test"));

        (await repo.GetByEmailAsync("sam@example.test")).Select(t => t.Subject).Should().Equal("new", "old");
        (await repo.GetByIdAsync(old.Id)).Should().NotBeNull();
        (await repo.GetByTicketNumberAsync(old.TicketNumber)).Should().NotBeNull();
    }

    [Fact]
    public async Task Login_code_is_active_only_while_unused_and_unexpired()
    {
        var repo = new LoginCodeRepository(_db);
        var userId = Guid.NewGuid();
        LoginCode Code(string code, int minutes) =>
            new() { Id = Guid.NewGuid(), UserId = userId, Code = code, ExpiresAt = DateTime.UtcNow.AddMinutes(minutes) };
        var live = await repo.CreateAsync(Code("111111", 5));
        await repo.CreateAsync(Code("222222", -1));

        (await repo.GetActiveAsync(userId, "111111")).Should().NotBeNull();
        (await repo.GetActiveAsync(userId, "222222")).Should().BeNull();
        (await repo.GetActiveAsync(Guid.NewGuid(), "111111")).Should().BeNull();
        live.Used = true;
        await repo.UpdateAsync(live);
        (await repo.GetActiveAsync(userId, "111111")).Should().BeNull();
    }
}
