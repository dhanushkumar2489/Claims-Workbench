using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Maps a <see cref="ServiceResult{T}"/> to an HTTP response. Failures become RFC 7807 ProblemDetails.</summary>
public static class ServiceResultExtensions
{
    public static ActionResult<T> ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (result.IsSuccess) return controller.Ok(result.Value);

        var (status, title) = result.Error switch
        {
            ServiceError.NotFound          => (StatusCodes.Status404NotFound, "Not found"),
            ServiceError.Validation        => (StatusCodes.Status400BadRequest, "Validation failed"),
            ServiceError.InvalidTransition => (StatusCodes.Status409Conflict, "Status change not allowed"),
            ServiceError.StaleVersion      => (StatusCodes.Status409Conflict, "Claim was updated by someone else"),
            _                              => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = result.Message,
            Instance = controller.HttpContext.Request.Path
        };

        // Both 409 cases share a status code, so "code" lets the UI tell them apart.
        // StaleVersion means "reload"; InvalidTransition means "pick another status".
        problem.Extensions["code"] = result.Error.ToString();

        // Same traceId as the exception handler and framework errors, so every error shape matches.
        problem.Extensions["traceId"] = System.Diagnostics.Activity.Current?.Id ?? controller.HttpContext.TraceIdentifier;

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
