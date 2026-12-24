using Microsoft.EntityFrameworkCore;
using UserService.Core.Models;

namespace UserService.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<LoginCode> LoginCodes => Set<LoginCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Username).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(256);
            entity.HasIndex(u => u.PhoneNumber).IsUnique();
            entity.Property(u => u.PhoneNumber).HasMaxLength(16);
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Users_EmailOrPhone", "\"Email\" IS NOT NULL OR \"PhoneNumber\" IS NOT NULL"));
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.TicketNumber)
                  .ValueGeneratedOnAdd()
                  .UseIdentityColumn();
            entity.HasIndex(t => t.TicketNumber).IsUnique();
            entity.Property(t => t.Subject).HasMaxLength(50).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(1000).IsRequired();
            entity.Property(t => t.UserEmail).HasMaxLength(256).IsRequired();
            entity.Property(t => t.UserPhone).HasMaxLength(16);
            entity.Property(t => t.UserFirstName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.UserLastName).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<LoginCode>(entity =>
        {
            entity.HasKey(lc => lc.Id);
            entity.Property(lc => lc.Code).HasMaxLength(6).IsRequired();
            entity.HasOne(lc => lc.User)
                  .WithMany()
                  .HasForeignKey(lc => lc.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(lc => new { lc.UserId, lc.Used, lc.ExpiresAt });
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.UserId).IsUnique();
            entity.Property(p => p.DisplayName).HasMaxLength(100);
            entity.Property(p => p.Avatar).HasMaxLength(2048);
            entity.Property(p => p.Bio).HasMaxLength(500);
            entity.OwnsOne(p => p.Location, loc =>
            {
                loc.Property(l => l.AddressLine1).HasMaxLength(200).IsRequired();
                loc.Property(l => l.AddressLine2).HasMaxLength(200);
                loc.Property(l => l.City).HasMaxLength(100).IsRequired();
                loc.Property(l => l.State).HasMaxLength(100).IsRequired();
                loc.Property(l => l.ZipCode).HasMaxLength(20).IsRequired();
            });
            entity.HasOne(p => p.User)
                  .WithOne()
                  .HasForeignKey<UserProfile>(p => p.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
