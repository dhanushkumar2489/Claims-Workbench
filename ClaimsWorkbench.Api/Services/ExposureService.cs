using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Dashboard figures: KPI counts, outstanding exposure by market, and the "Needs attention" list.
///
/// Exposure rule:
///     Outstanding = max(EstimatedAmount - PaidAmount, 0), for OPEN claims only (not Closed and not Rejected).
/// A Closed or Rejected claim has no further liability, and an overpaid claim (Paid > Estimate) never counts
/// as negative exposure.
///
/// Currencies: SQL sums are always grouped by currency, so GBP is never added to EUR directly.
/// The per-currency totals are then converted with <see cref="CurrencyConverter"/> into the reporting currency.
/// </summary>
public class ExposureService(ClaimsDbContext db, IOptions<DashboardOptions> options, CurrencyConverter fx)
{
    private readonly DashboardOptions _opt = options.Value;

    /// <summary>
    /// The exposure rule for one claim. The SQL queries below use the same formula as a CASE expression
    /// (<see cref="OpenClaims"/> plus the "Estimated > Paid ? Estimated - Paid : 0" projection). Keep them in sync.
    /// </summary>
    public static decimal Outstanding(decimal estimated, decimal paid, ClaimStatus status) =>
        IsOpen(status) ? Math.Max(estimated - paid, 0m) : 0m;

    public static bool IsOpen(ClaimStatus status) => status is not (ClaimStatus.Closed or ClaimStatus.Rejected);

    /// <summary>Open claims as a translatable query (the equivalent of IsOpen, in SQL).</summary>
    private IQueryable<Claim> OpenClaims() =>
        db.Claims.AsNoTracking().Where(c => c.Status != ClaimStatus.Closed && c.Status != ClaimStatus.Rejected);

    private CurrencyAmountDto ToReporting(decimal amount, string currency) =>
        new(fx.ReportingCurrency, fx.ToReporting(amount, currency));

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var counts = await db.Claims.AsNoTracking()
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);

        // Every status in workflow (enum) order, including the ones with zero claims, so the UI layout is stable.
        var byStatus = Enum.GetValues<ClaimStatus>()
            .Select(s => new StatusCountDto(s, counts.GetValueOrDefault(s)))
            .ToList();

        var exposureRows = await OpenClaims()
            .GroupBy(c => c.Policy.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                Amount = g.Sum(c => c.EstimatedAmount > c.PaidAmount ? c.EstimatedAmount - c.PaidAmount : 0m)
            })
            .ToListAsync(ct);

        // One row per currency, so there are only a few rows. Ordering in memory keeps the SQL simple.
        var byCurrency = exposureRows
            .OrderBy(x => x.Currency)
            .Select(x => new CurrencyAmountDto(x.Currency, x.Amount))
            .ToList();

        // Convert each currency's total, then add them up. Every term is in the reporting currency.
        var total = new CurrencyAmountDto(fx.ReportingCurrency,
            byCurrency.Sum(x => fx.ToReporting(x.Amount, x.Currency)));

        return new DashboardSummaryDto(
            TotalClaims: counts.Values.Sum(),
            OpenClaims: byStatus.Where(s => IsOpen(s.Status)).Sum(s => s.Count),
            UnderReview: counts.GetValueOrDefault(ClaimStatus.UnderReview),
            AwaitingDocuments: counts.GetValueOrDefault(ClaimStatus.AwaitingDocuments),
            ByStatus: byStatus,
            OutstandingExposure: total,
            OutstandingByCurrency: byCurrency);
    }

    /// <summary>
    /// Outstanding exposure per market. Each market trades in a single currency. Ordered by the converted
    /// amount, highest first, so markets in different currencies are compared fairly.
    /// </summary>
    public async Task<IReadOnlyList<MarketExposureDto>> GetExposureByMarketAsync(CancellationToken ct)
    {
        var rows = await OpenClaims()
            .GroupBy(c => new { c.Policy.Market, c.Policy.Currency })
            .Select(g => new
            {
                g.Key.Market,
                g.Key.Currency,
                OpenClaims = g.Count(),
                TotalEstimated = g.Sum(c => c.EstimatedAmount),
                TotalPaid = g.Sum(c => c.PaidAmount),
                Outstanding = g.Sum(c => c.EstimatedAmount > c.PaidAmount ? c.EstimatedAmount - c.PaidAmount : 0m)
            })
            .ToListAsync(ct);

        // One row per market, so the result is small. Convert and order in memory.
        return rows
            .Select(x => new MarketExposureDto(x.Market, x.Currency, x.OpenClaims, x.TotalEstimated, x.TotalPaid,
                x.Outstanding, ToReporting(x.Outstanding, x.Currency)))
            .OrderByDescending(x => x.OutstandingReporting.Amount)
            .ThenBy(x => x.Market)
            .ToList();
    }

    /// <summary>
    /// Open claims that need action. A claim appears once, with every reason that applies:
    ///   - AwaitingDocuments for more than AwaitingDocumentsDays
    ///   - AwaitingPayment for more than AwaitingPaymentDays
    ///   - still Submitted (not picked up) after SubmittedDays
    ///   - outstanding amount at least HighValueOutstanding, measured in the reporting currency
    /// "Days in status" are counted from UpdatedAt. Only a status change updates a claim row
    /// (documents and communications are separate tables), so UpdatedAt is the time of the last status change.
    /// Ordered by the longest wait first, then the highest converted outstanding amount.
    /// </summary>
    public async Task<IReadOnlyList<AttentionClaimDto>> GetAttentionAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var docsCutoff = now.AddDays(-_opt.AwaitingDocumentsDays);
        var paymentCutoff = now.AddDays(-_opt.AwaitingPaymentDays);
        var submittedCutoff = now.AddDays(-_opt.SubmittedDays);
        var highValue = _opt.HighValueOutstanding;

        // The high-value threshold is in the reporting currency, but SQL compares local amounts.
        // As a pre-filter, use the lowest local amount that could reach the threshold in any configured currency.
        // The exact converted check is done in memory below.
        var localPreFilter = fx.LowestLocalAmountFor(highValue);

        // Filter in SQL so only the candidate rows are loaded.
        var candidates = await OpenClaims()
            .Where(c =>
                (c.Status == ClaimStatus.AwaitingDocuments && c.UpdatedAt < docsCutoff) ||
                (c.Status == ClaimStatus.AwaitingPayment && c.UpdatedAt < paymentCutoff) ||
                (c.Status == ClaimStatus.Submitted && c.UpdatedAt < submittedCutoff) ||
                (c.EstimatedAmount - c.PaidAmount >= localPreFilter))
            .Select(c => new
            {
                c.Id, c.ClaimNumber, ClaimantName = c.Policy.Claimant.FullName, c.Policy.Market,
                c.Status, c.EstimatedAmount, c.PaidAmount, c.Policy.Currency, c.UpdatedAt
            })
            .ToListAsync(ct);

        return candidates
            .Select(c =>
            {
                var outstanding = Outstanding(c.EstimatedAmount, c.PaidAmount, c.Status);
                var converted = ToReporting(outstanding, c.Currency);
                var days = (int)(now - c.UpdatedAt).TotalDays;

                var reasons = new List<string>();
                if (c.Status == ClaimStatus.AwaitingDocuments && c.UpdatedAt < docsCutoff)
                    reasons.Add($"Awaiting documents for {days} days");
                if (c.Status == ClaimStatus.AwaitingPayment && c.UpdatedAt < paymentCutoff)
                    reasons.Add($"Awaiting payment for {days} days");
                if (c.Status == ClaimStatus.Submitted && c.UpdatedAt < submittedCutoff)
                    reasons.Add($"Not picked up for {days} days");
                if (converted.Amount >= highValue)
                    reasons.Add($"High value: {converted.Amount:N0} {converted.Currency} outstanding");

                return new AttentionClaimDto(c.Id, c.ClaimNumber, c.ClaimantName, c.Market, c.Status,
                    outstanding, c.Currency, converted, days, reasons);
            })
            .Where(x => x.Reasons.Count > 0)   // drops pre-filter hits that are below the threshold once converted
            .OrderByDescending(x => x.DaysInStatus)
            .ThenByDescending(x => x.OutstandingReporting.Amount)
            .Take(_opt.MaxItems)
            .ToList();
    }
}
