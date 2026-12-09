namespace ClaimsWorkbench.Api.Data;

// API contracts for the claims endpoints. Entities are never returned directly, so the JSON shape
// stays stable even if the tables change, and no navigation-property cycles end up in the output.

/// <summary>Query string for GET /api/claims. Every field is optional.</summary>
public class ClaimQuery
{
    /// <summary>Matches part of the claim number, the policy number or the claimant name.</summary>
    public string? Search { get; set; }
    public ClaimStatus? Status { get; set; }
    public ClaimType? Type { get; set; }
    public string? Market { get; set; }

    /// <summary>claimNumber | reportedAt | updatedAt | status | claimant | market | estimatedAmount. Default: reportedAt.</summary>
    public string? SortBy { get; set; }

    /// <summary>asc | desc. Default: desc.</summary>
    public string? SortDir { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>
    /// Claims per status for the current search, type and market filters, ignoring the status filter itself.
    /// The list's status chips use these counts. Only set by the claims search.
    /// </summary>
    public IReadOnlyList<StatusCountDto>? StatusCounts { get; init; }
}

/// <summary>One row in the claims list.</summary>
public record ClaimListItemDto(
    int Id,
    string ClaimNumber,
    string ClaimantName,
    string PolicyNumber,
    string Market,
    ClaimType ClaimType,
    ClaimStatus Status,
    DateTime ReportedAt,
    decimal EstimatedAmount,
    decimal PaidAmount,
    string Currency,
    string? AssignedAdjuster,
    DateTime UpdatedAt);

public record ClaimantDto(
    int Id, string FullName, string? Email, string? Phone,
    string? AddressLine, string? City, string? Country);

public record PolicyDto(
    int Id, string PolicyNumber, string Market, ClaimType ProductType, string Currency,
    decimal CoverageLimit, decimal Excess, DateOnly StartDate, DateOnly EndDate);

public record LiabilityDto(LiabilityDecision Decision, byte? Percent, string? Notes);

public record ClaimEventDto(
    int Id, ClaimEventType EventType, ClaimStatus? FromStatus, ClaimStatus? ToStatus,
    string? Comment, string PerformedBy, DateTime OccurredAt);

/// <summary>Full claim for the detail screen. The timeline (events) is included, newest first.</summary>
public record ClaimDetailDto(
    int Id,
    string ClaimNumber,
    ClaimType ClaimType,
    ClaimStatus Status,
    string Description,
    DateOnly IncidentDate,
    string? IncidentLocation,
    DateTime ReportedAt,
    decimal EstimatedAmount,
    decimal PaidAmount,
    string? AssignedAdjuster,
    DateTime UpdatedAt,
    int Version,
    ClaimantDto Claimant,
    PolicyDto Policy,
    LiabilityDto Liability,
    IReadOnlyList<ClaimEventDto> Events)
{
    /// <summary>Valid next statuses, from ClaimStatusRules. The UI uses these for the "Change status" dropdown.</summary>
    public IReadOnlyList<ClaimStatus> AllowedNextStatuses => Services.ClaimStatusRules.AllowedNext(Status);
}
