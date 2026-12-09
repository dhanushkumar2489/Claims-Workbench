using System.ComponentModel.DataAnnotations;

namespace ClaimsWorkbench.Api.Data;

/// <summary>A partner repairer, from the fixed list in <c>Services/PartnerRepairers.cs</c>.</summary>
public record RepairerDto(string Name, string Market, string Email, string Phone);

public record CommunicationDto(
    int Id,
    CommunicationDirection Direction,
    RecipientType RecipientType,
    string Recipient,
    string Subject,
    string Body,
    string SentBy,
    DateTime SentAt);

/// <summary>Body for POST /api/claims/{id}/communications.</summary>
public class CreateCommunicationRequest
{
    /// <summary>Outbound (we sent it) or Inbound (we received it and are logging it). Default: Outbound.</summary>
    public CommunicationDirection Direction { get; set; } = CommunicationDirection.Outbound;

    [Required]
    public RecipientType? RecipientType { get; set; }

    /// <summary>
    /// Required when RecipientType is Repairer, and must be a partner repairer in the claim's market.
    /// Ignored for Claimant, because the claim's own claimant is used.
    /// </summary>
    [MaxLength(150)]
    public string? RepairerName { get; set; }

    [Required, MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Body { get; set; } = string.Empty;
}
