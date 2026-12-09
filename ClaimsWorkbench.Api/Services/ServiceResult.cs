namespace ClaimsWorkbench.Api.Services;

/// <summary>Expected business outcomes of a write. The controller maps each one to an HTTP status.</summary>
public enum ServiceError
{
    None,
    NotFound,          // 404
    Validation,        // 400
    InvalidTransition, // 409: the move is not allowed from the current status
    StaleVersion       // 409: someone else changed the claim since the client read it
}

/// <summary>
/// Result of a service write. Expected failures (not found, not allowed, stale) are returned as values,
/// not thrown, because they are normal outcomes. Exceptions are kept for real faults.
/// </summary>
public record ServiceResult<T>(T? Value, ServiceError Error = ServiceError.None, string? Message = null)
{
    public bool IsSuccess => Error == ServiceError.None;

    public static ServiceResult<T> Ok(T value) => new(value);
    public static ServiceResult<T> Fail(ServiceError error, string message) => new(default, error, message);
}
