using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class UserRepository(StoredProcedureExecutor database) : IUserRepository
{
    public Task<UserResponse> CreateAsync(string fullName, int roleId, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<UserResponse>(
            StoredProcedures.User.Create, new { FullName = fullName, RoleId = roleId }, cancellationToken);

    public Task<UserResponse> GetByIdAsync(int userId, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<UserResponse>(
            StoredProcedures.User.GetById, new { UserId = userId }, cancellationToken);

    public Task<PagedResult<UserResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<UserResponse>(StoredProcedures.User.List, parameters: null, page, cancellationToken);
}
