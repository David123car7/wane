using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Wane.Application.Common;

namespace Wane.Api.ErrorHandling;

/// <summary>
/// The single place that turns exceptions into HTTP responses. The Application exceptions become
/// their status code (not found 404, conflict 409, concurrency 409, unauthorized 401, forbidden 403), an <see cref="ArgumentException"/> from an entity rule becomes a 400, and anything else becomes a 500,
/// always as a <see cref="ProblemDetails"/> body.
/// </summary>
public sealed class ExceptionHandler(
    ILogger<ExceptionHandler> logger,
    IProblemDetailsService problemDetailsService
) : IExceptionHandler
{
    /// <summary>
    /// Writes the response for an exception that was not handled by a controller.
    /// </summary>
    /// <param name="httpContext">The context of the failed request.</param>
    /// <param name="exception">The exception that was thrown.</param>
    /// <param name="cancellationToken">Token that is cancelled when the request is aborted.</param>
    /// <returns><c>true</c> if the response was written, so no other handler runs.</returns>
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        // The client left, so nobody is waiting for a response and it is not an error.
        if (
            exception is OperationCanceledException
            && httpContext.RequestAborted.IsCancellationRequested
        )
            return true;

        (int status, string title, string? detail) = exception switch
        {
            // A value that breaks a rule of an entity. The message holds the rule and the length, never the value.
            ArgumentException => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                exception.Message
            ),
            NotFoundException => (StatusCodes.Status404NotFound, "Not Found", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            ConcurrencyException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            ForbiddenException => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                exception.Message
            ),
            UnauthorizedException => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                exception.Message
            ),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null),
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");
        else
            logger.LogInformation(
                "Request failed with {Status}: {Message}",
                status,
                exception.Message
            );

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = status,
                    Title = title,
                    Detail = detail,
                },
            }
        );
    }
}
