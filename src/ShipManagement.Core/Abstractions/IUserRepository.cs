using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface IUserRepository
{
    Task<User> CreateAsync(string fullName, int roleId, CancellationToken cancellationToken);

    Task<User> GetByIdAsync(int userId, CancellationToken cancellationToken);

    Task<PagedResult<User>> ListAsync(PageRequest page, CancellationToken cancellationToken);
}
