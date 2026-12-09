using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Middleware;

/// <summary>
/// The last line of defence: turns any unhandled exception into an RFC 7807 ProblemDetails response,
/// so the Angular app always gets the same JSON error shape and never an HTML error page or a stack trace.
///
/// Expected business failures (404, 409, 400) don't get here. The services return them as values
/// (ServiceResult). This handler is for real faults, plus a few infrastructure cases mapped to clearer statuses:
///
///   DbUpdateConcurrencyException -> 409 StaleVersion  (backstop, if a write path forgets to catch it)
///   SqlException (DB unreachable) -> 503 DatabaseUnavailable, with a hint to run setup-db.cmd
///   BadHttpRequestException      -> its own status (e.g. 400 bad body, 413 request too large)
///   OperationCanceledException   -> no body; the client went away
///   anything else                -> 500. Exception details are shown only in Development.
///
/// Every response carries a traceId that matches the server log entry, so a user's error can be found in the logs.
/// Registered with AddExceptionHandler + UseExceptionHandler, the built-in .NET exception middleware.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment env,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {Method} {Path} was cancelled by the client.", http.Request.Method, http.Request.Path);
            return true;   // nobody is listening for a response
        }

        var (status, title, code, detail) = exception switch
        {
            DbUpdateConcurrencyException =>
                (StatusCodes.Status409Conflict, "Claim was updated by someone else", "StaleVersion",
                 "The record was changed by another user. Reload and try again."),

            SqlException =>
                (StatusCodes.Status503ServiceUnavailable, "Database unavailable", "DatabaseUnavailable",
                 "The claims database could not be reached. If this is the first run, create it with 'database\\setup-db.cmd'."),

            BadHttpRequestException bad =>
                (bad.StatusCode, "Bad request", "BadRequest", bad.Message),

            _ =>
                (StatusCodes.Status500InternalServerError, "Unexpected error", "ServerError",
                 env.IsDevelopment() ? exception.Message : "Something went wrong. Please try again, or contact support with the trace id.")
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception for {Method} {Path} -> {Status}", http.Request.Method, http.Request.Path, status);
        else
            logger.LogWarning(exception, "Request failed for {Method} {Path} -> {Status}", http.Request.Method, http.Request.Path, status);

        http.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = http.Request.Path
        };
        problem.Extensions["code"] = code;
        if (env.IsDevelopment() && status >= 500)
            problem.Extensions["exception"] = exception.GetType().FullName;

        // Writes application/problem+json and applies CustomizeProblemDetails (adds the traceId).
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
