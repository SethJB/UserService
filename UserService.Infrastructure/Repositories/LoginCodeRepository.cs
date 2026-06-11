using Microsoft.EntityFrameworkCore;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Infrastructure.Data;

namespace UserService.Infrastructure.Repositories;

public class LoginCodeRepository : ILoginCodeRepository
{
    private readonly AppDbContext _context;

    public LoginCodeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<LoginCode> CreateAsync(LoginCode loginCode)
    {
        _context.LoginCodes.Add(loginCode);
        await _context.SaveChangesAsync();
        return loginCode;
    }

    public Task<LoginCode?> GetActiveAsync(Guid userId, string code) =>
        _context.LoginCodes.FirstOrDefaultAsync(lc =>
            lc.UserId == userId &&
            lc.Code == code &&
            !lc.Used &&
            lc.ExpiresAt > DateTime.UtcNow);

    public async Task UpdateAsync(LoginCode loginCode)
    {
        _context.LoginCodes.Update(loginCode);
        await _context.SaveChangesAsync();
    }
}
