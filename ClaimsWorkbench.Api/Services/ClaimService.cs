using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Claims: search and list, detail, lookups, and the status workflow.</summary>
public class ClaimService(ClaimsDbContext db, CurrentUser currentUser)
{
    public const int MaxPageSize = 100;

    public async Task<PagedResult<ClaimListItemDto>> SearchAsync(ClaimQuery q, CancellationToken ct)
    {
        var page = Math.Max(q.Page, 1);
        var pageSize = Math.Clamp(q.PageSize, 1, MaxPageSize);

        // Read-only query: no change tracking needed.
        IQueryable<Claim> claims = db.Claims.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            claims = claims.Where(c =>
                c.ClaimNumber.Contains(term) ||
                c.Policy.PolicyNumber.Contains(term) ||
                c.Policy.Claimant.FullName.Contains(term));
        }

        // Chip counts: every filter except status, so each chip shows what it would return if selected.
        var countsByStatus = await claims
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        var statusCounts = Enum.GetValues<ClaimStatus>()
            .Select(st => new StatusCountDto(st, countsByStatus.GetValueOrDefault(st)))
            .ToList();

        if (q.Status is { } status) claims = claims.Where(c => c.Status == status);
        if (q.Type is { } type) claims = claims.Where(c => c.ClaimType == type);
        if (!string.IsNullOrWhiteSpace(q.Market)) claims = claims.Where(c => c.Policy.Market == q.Market);

        var total = await claims.CountAsync(ct);

        var items = await ApplySort(claims, q.SortBy, q.SortDir)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ClaimListItemDto(
                c.Id,
                c.ClaimNumber,
                c.Policy.Claimant.FullName,
                c.Policy.PolicyNumber,
                c.Policy.Market,
                c.ClaimType,
                c.Status,
                c.ReportedAt,
                c.EstimatedAmount,
                c.PaidAmount,
                c.Policy.Currency,
                c.AssignedAdjuster,
                c.UpdatedAt))
            .ToListAsync(ct);

        return new PagedResult<ClaimListItemDto>(items, page, pageSize, total) { StatusCounts = statusCounts };
    }

    public async Task<ClaimDetailDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await db.Claims.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ClaimDetailDto(
                c.Id,
                c.ClaimNumber,
                c.ClaimType,
                c.Status,
                c.Description,
                c.IncidentDate,
                c.IncidentLocation,
                c.ReportedAt,
                c.EstimatedAmount,
                c.PaidAmount,
                c.AssignedAdjuster,
                c.UpdatedAt,
                c.Version,
                new ClaimantDto(
                    c.Policy.Claimant.Id, c.Policy.Claimant.FullName, c.Policy.Claimant.Email,
                    c.Policy.Claimant.Phone, c.Policy.Claimant.AddressLine, c.Policy.Claimant.City,
                    c.Policy.Claimant.Country),
                new PolicyDto(
                    c.Policy.Id, c.Policy.PolicyNumber, c.Policy.Market, c.Policy.ProductType,
                    c.Policy.Currency, c.Policy.CoverageLimit, c.Policy.Excess,
                    c.Policy.StartDate, c.Policy.EndDate),
                new LiabilityDto(c.LiabilityDecision, c.LiabilityPercent, c.LiabilityNotes),
                c.Events
                    .OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id)
                    .Select(e => new ClaimEventDto(
                        e.Id, e.EventType, e.FromStatus, e.ToStatus, e.Comment, e.PerformedBy, e.OccurredAt))
                    .ToList()))
            .SingleOrDefaultAsync(ct);
    }

    /// <summary>
    /// Moves a claim to a new status and writes the matching timeline event.
    ///
    /// The checks run in this order:
    ///   1. Claim exists                        -> otherwise 404
    ///   2. Client's Version matches            -> otherwise 409 StaleVersion (its view of the status may be wrong)
    ///   3. Transition allowed by the rules     -> otherwise 409 InvalidTransition
    ///   4. Comment present when required       -> otherwise 400
    ///
    /// Atomicity: the claim UPDATE and the event INSERT are saved in one SaveChangesAsync call, and EF Core
    /// wraps that in a single database transaction. Either both are written or neither is, so the audit trail
    /// can never miss a status change.
    ///
    /// Concurrency: the UPDATE runs as "WHERE Id = @id AND Version = @clientVersion". If another user saved
    /// between our read and our write, 0 rows change, EF throws DbUpdateConcurrencyException, and we return
    /// 409 StaleVersion. Nothing is written.
    /// </summary>
    public async Task<ServiceResult<ClaimDetailDto>> ChangeStatusAsync(int id, ChangeStatusRequest request, CancellationToken ct)
    {
        var newStatus = request.NewStatus!.Value;   // [Required] is validated by [ApiController] before we get here
        var clientVersion = request.Version!.Value;
        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        var claim = await db.Claims.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (claim is null)
            return ServiceResult<ClaimDetailDto>.Fail(ServiceError.NotFound, $"Claim {id} was not found.");

        if (claim.Version != clientVersion)
            return ServiceResult<ClaimDetailDto>.Fail(ServiceError.StaleVersion,
                $"Claim {claim.ClaimNumber} was updated by someone else (your version {clientVersion}, current version {claim.Version}). Reload and try again.");

        var oldStatus = claim.Status;
        if (!ClaimStatusRules.CanTransition(oldStatus, newStatus))
        {
            var allowed = ClaimStatusRules.AllowedNext(oldStatus);
            var allowedText = allowed.Count == 0 ? "none - this status is final" : string.Join(", ", allowed);
            return ServiceResult<ClaimDetailDto>.Fail(ServiceError.InvalidTransition,
                $"Cannot change status from {oldStatus} to {newStatus}. Allowed: {allowedText}.");
        }

        if (ClaimStatusRules.RequiresComment(newStatus) && comment is null)
            return ServiceResult<ClaimDetailDto>.Fail(ServiceError.Validation,
                $"A comment is required when changing status to {newStatus}.");

        var now = DateTime.UtcNow;

        // Use the client's version as the concurrency check, so the WHERE clause guards against a
        // change made between this read and the save, not just one made before the request.
        db.Entry(claim).Property(c => c.Version).OriginalValue = clientVersion;

        claim.Status = newStatus;
        claim.UpdatedAt = now;
        claim.Version = clientVersion + 1;

        db.ClaimEvents.Add(new ClaimEvent
        {
            ClaimId = claim.Id,
            EventType = ClaimEventType.StatusChanged,
            FromStatus = oldStatus,
            ToStatus = newStatus,
            Comment = comment,
            PerformedBy = currentUser.Name,
            OccurredAt = now
        });

        try
        {
            await db.SaveChangesAsync(ct);   // one transaction: UPDATE Claims + INSERT ClaimEvents
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<ClaimDetailDto>.Fail(ServiceError.StaleVersion,
                $"Claim {claim.ClaimNumber} was updated by someone else while you were saving. Reload and try again.");
        }

        // Return the fresh state (new status, version and timeline), so the UI can render it directly.
        var updated = await GetByIdAsync(id, ct);
        return ServiceResult<ClaimDetailDto>.Ok(updated!);
    }

    /// <summary>Distinct markets, for the claims list filter dropdown.</summary>
    public async Task<IReadOnlyList<string>> GetMarketsAsync(CancellationToken ct) =>
        await db.Policies.AsNoTracking()
            .Select(p => p.Market).Distinct().OrderBy(m => m)
            .ToListAsync(ct);

    // Whitelisted sort columns. Unknown values fall back to the default instead of erroring.
    // Id is always the final tie-breaker, so paging is stable.
    private static IQueryable<Claim> ApplySort(IQueryable<Claim> q, string? sortBy, string? sortDir)
    {
        var asc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<Claim> ordered = (sortBy?.ToLowerInvariant()) switch
        {
            "claimnumber"     => asc ? q.OrderBy(c => c.ClaimNumber)            : q.OrderByDescending(c => c.ClaimNumber),
            "updatedat"       => asc ? q.OrderBy(c => c.UpdatedAt)              : q.OrderByDescending(c => c.UpdatedAt),
            "status"          => asc ? q.OrderBy(c => c.Status)                 : q.OrderByDescending(c => c.Status),
            "claimant"        => asc ? q.OrderBy(c => c.Policy.Claimant.FullName) : q.OrderByDescending(c => c.Policy.Claimant.FullName),
            "market"          => asc ? q.OrderBy(c => c.Policy.Market)          : q.OrderByDescending(c => c.Policy.Market),
            "estimatedamount" => asc ? q.OrderBy(c => c.EstimatedAmount)        : q.OrderByDescending(c => c.EstimatedAmount),
            _                 => asc ? q.OrderBy(c => c.ReportedAt)             : q.OrderByDescending(c => c.ReportedAt),
        };

        return asc ? ordered.ThenBy(c => c.Id) : ordered.ThenByDescending(c => c.Id);
    }
}
