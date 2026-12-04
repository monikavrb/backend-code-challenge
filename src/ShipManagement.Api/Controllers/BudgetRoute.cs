using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

/// <summary>The route values that identify one budget.</summary>
/// <remarks>
/// Kept in the API rather than in Core because it needs MVC's route binding names. Those and the
/// display names keep the route's spelling, so validation errors name shipCode, accountNumber
/// and period, as the other endpoints do.
/// </remarks>
public sealed class BudgetRoute
{
    /// <summary>Ship code, for example SHIP01.</summary>
    [FromRoute(Name = "shipCode")]
    [Display(Name = "shipCode")]
    [ShipCode]
    public string? ShipCode { get; init; }

    /// <summary>A child account, for example 7120000.</summary>
    [FromRoute(Name = "accountNumber")]
    [Display(Name = "accountNumber")]
    [AccountNumber]
    public string? AccountNumber { get; init; }

    /// <summary>Accounting period as yyyy-MM, for example 2025-07.</summary>
    [FromRoute(Name = "period")]
    [Display(Name = "period")]
    [AccountPeriod]
    public string? Period { get; init; }

    /// <summary>The budget's key. Call it only once the route has passed validation.</summary>
    public BudgetKey ToKey() => new(ShipCode!, AccountNumber!, AccountPeriod.Parse(Period!));
}
