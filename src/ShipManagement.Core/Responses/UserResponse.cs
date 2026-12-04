namespace ShipManagement.Core.Responses;

public sealed class UserResponse
{
    public required int UserId { get; init; }

    public required string FullName { get; init; }

    public required int RoleId { get; init; }

    public required string RoleName { get; init; }

    public required DateTime CreatedAtUtc { get; init; }
}
