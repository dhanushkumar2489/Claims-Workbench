namespace ClaimsWorkbench.Api.Data;

/// <summary>A message logged against a claim, to or from the claimant or a partner repairer. Maps to dbo.Communications.</summary>
public class Communication
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public CommunicationDirection Direction { get; set; }
    public RecipientType RecipientType { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string SentBy { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }

    public Claim Claim { get; set; } = null!;
}
