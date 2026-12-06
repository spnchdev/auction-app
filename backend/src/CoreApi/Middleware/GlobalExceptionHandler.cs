using BuildingBlocks.Domain;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoreApi.Middleware;

/// <summary>
/// Maps domain, validation, and optimistic concurrency exceptions to RFC 7807 ProblemDetails responses.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case DomainException domainEx:
                problem = new ProblemDetails
                {
                    Status = domainEx.StatusCode,
                    Title = domainEx.Code,
                    Detail = domainEx.Message,
                    Type = $"https://auction-platform.local/errors/{domainEx.Code.ToLowerInvariant().Replace('_', '-')}"
                };
                problem.Extensions["code"] = domainEx.Code;
                if (domainEx.Extensions is not null)
                {
                    foreach (var kvp in domainEx.Extensions)
                    {
                        problem.Extensions[kvp.Key] = kvp.Value;
                    }
                }
                break;

            case ValidationException validationEx:
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation Failed",
                    Detail = string.Join(" ", validationEx.Errors.Select(e => e.ErrorMessage)),
                    Type = "https://auction-platform.local/errors/validation-error"
                };
                problem.Extensions["code"] = ErrorCodes.ValidationError;
                problem.Extensions["errors"] = validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                break;

            case DbUpdateConcurrencyException:
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Concurrency Conflict",
                    Detail = "The lot was updated by another participant. Please refresh and try again.",
                    Type = "https://auction-platform.local/errors/concurrency-conflict"
                };
                problem.Extensions["code"] = ErrorCodes.ConcurrencyConflict;
                break;

            default:
                _logger.LogError(exception, "Unhandled exception processing {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred.",
                    Type = "https://auction-platform.local/errors/internal-error"
                };
                problem.Extensions["code"] = "INTERNAL_ERROR";
                break;
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
        return true;
    }
}
