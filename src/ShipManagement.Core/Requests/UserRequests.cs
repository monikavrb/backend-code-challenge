using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

public sealed class CreateUserRequest
{
    /// <summary>Letters, accented ones included, and spaces only.</summary>
    [Required]
    [StringLength(100)]
    [PersonName]
    public string? Name { get; init; }

    /// <summary>Id of an existing role, as listed by GET /api/v1/roles.</summary>
    [Required]
    [Range(1, byte.MaxValue)]
    public int? RoleId { get; init; }
}
