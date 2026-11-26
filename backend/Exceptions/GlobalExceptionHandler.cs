using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace backend.Exceptions;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ProductNotFoundException ex =>
                (404, "Product Not Found", ex.Message),

            DuplicateSkuException ex =>
                (409, "Duplicate Product SKU", ex.Message),

            CategoryNotFoundException ex =>
                (400, "Invalid Category", ex.Message),
            InvalidRegistrationException ex =>
              (400, "Invalid Registration", ex.Message),
            DuplicateEmailException ex =>
              (409, "Duplicate Email", ex.Message),

            _ =>
                (500, "Internal Server Error",
                    "An unexpected error occurred.")
        };

        if (statusCode == 500)
        {
            _logger.LogError(
                exception,
                "An unexpected exception occurred.");
        }
        else
        {
            _logger.LogWarning(
                exception,
                "A handled business exception occurred.");
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = statusCode;

        httpContext.Response.ContentType =
            "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
              cancellationToken
        );

        return true;
    }
}