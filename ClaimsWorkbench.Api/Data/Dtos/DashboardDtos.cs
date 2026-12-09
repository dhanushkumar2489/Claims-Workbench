namespace ClaimsWorkbench.Api.Data;

// API contracts for the dashboard endpoints (api/dashboard/*).
//
// Claim amounts are in their policy's currency (GBP or EUR). Dashboard totals are also converted into one
// reporting currency (Currency:ReportingCurrency, using the fixed rates in appsettings.json), so they can be
// added up and compared. The original-currency figures are returned as well, so nothing is hidden by the conversion.

/// <summary>An amount in one currency.</summary>
public record CurrencyAmountDto(string Currency, decimal Amount);

public record StatusCountDto(ClaimStatus Status, int Count);

/// <summary>GET /api/dashboard/summary: the KPI cards.</summary>
public record DashboardSummaryDto(
    int TotalClaims,
    int OpenClaims,
    int UnderReview,
    int AwaitingDocuments,
    // Count for every status, including zero counts, in workflow order.
    IReadOnlyList<StatusCountDto> ByStatus,
    // Outstanding exposure across all open claims, converted into the reporting currency.
    CurrencyAmountDto OutstandingExposure,
    // The same exposure before conversion, one entry per original currency.
    IReadOnlyList<CurrencyAmountDto> OutstandingByCurrency);

/// <summary>One row of GET /api/dashboard/exposure. Amounts are in the market's own currency, plus Outstanding converted.</summary>
public record MarketExposureDto(
    string Market,
    string Currency,
    int OpenClaims,
    decimal TotalEstimated,
    decimal TotalPaid,
    decimal Outstanding,
    CurrencyAmountDto OutstandingReporting);

/// <summary>One row of GET /api/dashboard/attention: an open claim that needs action, and why.</summary>
public record AttentionClaimDto(
    int Id,
    string ClaimNumber,
    string ClaimantName,
    string Market,
    ClaimStatus Status,
    decimal Outstanding,
    string Currency,
    CurrencyAmountDto OutstandingReporting,
    // Whole days since the claim's last status change.
    int DaysInStatus,
    IReadOnlyList<string> Reasons);
