using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class UserRepository(StoredProcedureExecutor database) : IUserRepository
{
    public Task<User> CreateAsync(string fullName, int roleId, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<User>(
            "api.User_Create", new { FullName = fullName, RoleId = roleId }, cancellationToken);

    public Task<User> GetByIdAsync(int userId, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<User>("api.User_GetById", new { UserId = userId }, cancellationToken);

    public Task<PagedResult<User>> ListAsync(PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<User>("api.User_List", parameters: null, page, cancellationToken);
}
