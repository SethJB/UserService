using UserService.Core.Models;

namespace UserService.Core.Interfaces;

public interface ILoginCodeRepository
{
    Task<LoginCode> CreateAsync(LoginCode loginCode);
    Task<LoginCode?> GetActiveAsync(Guid userId, string code);
    Task UpdateAsync(LoginCode loginCode);
}
