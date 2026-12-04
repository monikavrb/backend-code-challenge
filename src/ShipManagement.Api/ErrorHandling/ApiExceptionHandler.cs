using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Exceptions;

namespace ShipManagement.Api.ErrorHandling;

/// <summary>Turns exceptions into ProblemDetails. Unexpected errors never expose their message.</summary>
public sealed partial class ApiExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        var (status, title, detail) = Describe(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            LogFailure(exception, httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            LogRejected(httpContext.Request.Method, httpContext.Request.Path, status, detail);
        }

        httpContext.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
        });
    }

    private static (int Status, string Title, string Detail) Describe(Exception exception) => exception switch
    {
        InvalidInputException => (StatusCodes.Status400BadRequest, ProblemTitles.InvalidRequest, exception.Message),
        NotFoundException => (StatusCodes.Status404NotFound, ProblemTitles.NotFound, exception.Message),
        ConflictException => (StatusCodes.Status409Conflict, ProblemTitles.Conflict, exception.Message),
        DatabaseUnavailableException =>
            (StatusCodes.Status503ServiceUnavailable, ProblemTitles.ServiceUnavailable, exception.Message),
        BadHttpRequestException badRequest =>
            (badRequest.StatusCode, ProblemTitles.InvalidRequest, "The request could not be read."),
        _ => (StatusCodes.Status500InternalServerError, ProblemTitles.ServerError, "An unexpected error occurred."),
    };

    [LoggerMessage(Level = LogLevel.Error, Message = "{Method} {Path} failed")]
    private partial void LogFailure(Exception exception, string method, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Method} {Path} rejected with {Status}: {Detail}")]
    private partial void LogRejected(string method, string path, int status, string detail);
}
