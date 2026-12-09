namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Thresholds for the "Needs attention" list. Bound from the "Dashboard" section of appsettings.json,
/// so the business can tune them without a code change.
/// </summary>
public class DashboardOptions
{
    public const string Section = "Dashboard";

    /// <summary>Flag claims that have been AwaitingDocuments for longer than this many days.</summary>
    public int AwaitingDocumentsDays { get; set; } = 7;

    /// <summary>Flag claims that have been AwaitingPayment (approved, payment not yet completed) for longer than this many days.</summary>
    public int AwaitingPaymentDays { get; set; } = 7;

    /// <summary>Flag claims still Submitted (nobody has picked them up) after this many days.</summary>
    public int SubmittedDays { get; set; } = 2;

    /// <summary>Flag open claims whose outstanding amount is at least this much, in the reporting currency (Currency:ReportingCurrency).</summary>
    public decimal HighValueOutstanding { get; set; } = 25000m;

    /// <summary>Maximum number of rows to return.</summary>
    public int MaxItems { get; set; } = 10;
}
