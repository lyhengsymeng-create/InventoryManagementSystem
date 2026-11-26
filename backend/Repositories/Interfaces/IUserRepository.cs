using backend.Models;

namespace backend.Repositories.Interfaces;

public interface IUserRepository
{
    Task <User?> GetByNormalizedEmailAsync(string email);

    Task AddAsync(User user);

    Task<int> SaveChangesAsync();
}