using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IUserRepository
{
    Task<UserResponse> CreateAsync(string fullName, int roleId, CancellationToken cancellationToken);

    Task<UserResponse> GetByIdAsync(int userId, CancellationToken cancellationToken);

    Task<PagedResult<UserResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken);
}
