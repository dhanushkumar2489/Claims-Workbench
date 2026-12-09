using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Read side of claims: search and list, detail, lookups. Business rules for writes come in later steps.</summary>
public class ClaimService(ClaimsDbContext db)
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
                c.AssignedAdjuster))
            .ToListAsync(ct);

        return new PagedResult<ClaimListItemDto>(items, page, pageSize, total);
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
            "status"          => asc ? q.OrderBy(c => c.Status)                 : q.OrderByDescending(c => c.Status),
            "claimant"        => asc ? q.OrderBy(c => c.Policy.Claimant.FullName) : q.OrderByDescending(c => c.Policy.Claimant.FullName),
            "market"          => asc ? q.OrderBy(c => c.Policy.Market)          : q.OrderByDescending(c => c.Policy.Market),
            "estimatedamount" => asc ? q.OrderBy(c => c.EstimatedAmount)        : q.OrderByDescending(c => c.EstimatedAmount),
            _                 => asc ? q.OrderBy(c => c.ReportedAt)             : q.OrderByDescending(c => c.ReportedAt),
        };

        return asc ? ordered.ThenBy(c => c.Id) : ordered.ThenByDescending(c => c.Id);
    }
}
