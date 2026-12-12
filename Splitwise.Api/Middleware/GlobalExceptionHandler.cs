using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Splitwise.BLL.Exceptions;

namespace Splitwise.Api.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            RequestValidationException => (400, "Validation failed"),
            BusinessRuleException => (400, "Business rule violated"),
            NotFoundException => (404, "Not found"),
            ForbiddenException => (403, "Forbidden"),
            ConflictException => (409, "Conflict"),
            ExchangeRateUnavailableException => (503, "Exchange rate service unavailable"),
            StorageUnavailableException => (503, "File storage unavailable"),
            // перевищено [RequestSizeLimit] / [RequestFormLimits]
            BadHttpRequestException { StatusCode: 413 } => (413, "Payload too large"),
            InvalidDataException => (413, "Payload too large"),
            BadHttpRequestException bad => (bad.StatusCode, "Bad request"),
            UnauthorizedAccessException => (401, "Unauthorized"),
            _ => (500, "Internal server error")
        };

        if (status == 500)
            logger.LogError(exception, "Unhandled exception");
        else
            logger.LogWarning("Handled {Type}: {Message}", exception.GetType().Name, exception.Message);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            // деталі внутрішніх помилок клієнту не показуємо
            Detail = status == 500 ? "An unexpected error occurred." : exception.Message,
            Instance = context.Request.Path
        };

        if (exception is RequestValidationException validation)
            problem.Extensions["errors"] = validation.Errors;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null,
            contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
