using Microsoft.EntityFrameworkCore;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Infrastructure.Data;

namespace UserService.Infrastructure.Repositories;

public class UserProfileRepository : IUserProfileRepository
{
    private readonly AppDbContext _context;

    public UserProfileRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<UserProfile?> GetByIdAsync(Guid id) =>
        _context.UserProfiles.FirstOrDefaultAsync(p => p.Id == id);

    public Task<UserProfile?> GetByUserIdAsync(Guid userId) =>
        _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    public async Task<UserProfile> CreateAsync(UserProfile userProfile)
    {
        _context.UserProfiles.Add(userProfile);
        await _context.SaveChangesAsync();
        return userProfile;
    }

    public async Task<UserProfile> UpdateAsync(UserProfile userProfile)
    {
        _context.UserProfiles.Update(userProfile);
        await _context.SaveChangesAsync();
        return userProfile;
    }

    public Task<bool> ExistsByUserIdAsync(Guid userId) =>
        _context.UserProfiles.AnyAsync(p => p.UserId == userId);
}
