namespace ClaimsWorkbench.Api.Data;

/// <summary>
/// A claim against a policy. Maps to dbo.Claims.
/// The claimant is reached through <see cref="Policy"/>, so it is not stored twice.
/// </summary>
public class Claim
{
    public int Id { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public int PolicyId { get; set; }
    public ClaimType ClaimType { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;
    public string Description { get; set; } = string.Empty;
    public DateOnly IncidentDate { get; set; }
    public string? IncidentLocation { get; set; }
    public DateTime ReportedAt { get; set; }

    public decimal EstimatedAmount { get; set; }
    public decimal PaidAmount { get; set; }

    public string? AssignedAdjuster { get; set; }

    public LiabilityDecision LiabilityDecision { get; set; } = LiabilityDecision.Pending;
    public byte? LiabilityPercent { get; set; }
    public string? LiabilityNotes { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Optimistic-concurrency token. EF adds "WHERE Version = @original" to every UPDATE,
    /// so a stale write affects 0 rows and throws DbUpdateConcurrencyException.
    /// The service layer increments it on each change.
    /// </summary>
    public int Version { get; set; } = 1;

    public Policy Policy { get; set; } = null!;
    public List<ClaimEvent> Events { get; set; } = [];
    public List<ClaimDocument> Documents { get; set; } = [];
    public List<Communication> Communications { get; set; } = [];
}
