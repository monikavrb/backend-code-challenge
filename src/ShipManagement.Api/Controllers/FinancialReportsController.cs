using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route("api/v1/ships/{shipCode}/financial-reports")]
public sealed class FinancialReportsController(FinancialReportService reports) : ApiControllerBase
{
    /// <summary>Budget and actual values for every account, for the period and year to date.</summary>
    [HttpGet("detail")]
    [ProducesResponseType<FinancialReportResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<FinancialReportResponse>> GetDetail(
        [ShipCode] string shipCode, [FromQuery] FinancialReportQuery query, CancellationToken cancellationToken) =>
        Ok(await reports.GetDetailAsync(shipCode, query, cancellationToken));

    /// <summary>The same figures for parent accounts only.</summary>
    [HttpGet("summary")]
    [ProducesResponseType<FinancialReportResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<FinancialReportResponse>> GetSummary(
        [ShipCode] string shipCode, [FromQuery] FinancialReportQuery query, CancellationToken cancellationToken) =>
        Ok(await reports.GetSummaryAsync(shipCode, query, cancellationToken));
}
