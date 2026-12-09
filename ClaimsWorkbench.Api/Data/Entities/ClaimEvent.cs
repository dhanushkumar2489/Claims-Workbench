namespace ClaimsWorkbench.Api.Data;

/// <summary>One entry in a claim's audit trail / timeline. Insert-only. Maps to dbo.ClaimEvents.</summary>
public class ClaimEvent
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public ClaimEventType EventType { get; set; }
    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus? ToStatus { get; set; }
    public string? Comment { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }

    public Claim Claim { get; set; } = null!;
}
