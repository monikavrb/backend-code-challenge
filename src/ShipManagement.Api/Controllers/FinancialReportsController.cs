using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route(ApiRoutes.FinancialReports)]
public sealed class FinancialReportsController(FinancialReportService reports) : ApiControllerBase
{
    private const string Detail = "detail";
    private const string Summary = "summary";

    /// <summary>Budget and actual values for every account, for the period and year to date.</summary>
    [HttpGet(Detail)]
    [ProducesResponseType<FinancialReportResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<FinancialReportResponse>> GetDetail(
        [ShipCode] string shipCode, [FromQuery] FinancialReportQuery query, CancellationToken cancellationToken) =>
        Ok(await reports.GetDetailAsync(shipCode, query, cancellationToken));

    /// <summary>The same figures for parent accounts only.</summary>
    [HttpGet(Summary)]
    [ProducesResponseType<FinancialReportResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<FinancialReportResponse>> GetSummary(
        [ShipCode] string shipCode, [FromQuery] FinancialReportQuery query, CancellationToken cancellationToken) =>
        Ok(await reports.GetSummaryAsync(shipCode, query, cancellationToken));
}
