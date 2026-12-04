using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Models;

/// <param name="Created">True when the budget is new, false when an existing one was replaced or kept.</param>
public sealed record BudgetSetResult(BudgetResponse Budget, bool Created);
