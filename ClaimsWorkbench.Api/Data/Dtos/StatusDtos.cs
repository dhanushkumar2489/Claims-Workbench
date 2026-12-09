using System.ComponentModel.DataAnnotations;

namespace ClaimsWorkbench.Api.Data;

/// <summary>Body for PATCH /api/claims/{id}/status.</summary>
public class ChangeStatusRequest
{
    /// <summary>The status to move to. It must be allowed from the current status.</summary>
    [Required]
    public ClaimStatus? NewStatus { get; set; }

    /// <summary>Why the status changed. Required when rejecting. Stored on the timeline event.</summary>
    [MaxLength(1000)]
    public string? Comment { get; set; }

    /// <summary>The claim Version the client last read. A mismatch means someone else changed the claim (409).</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? Version { get; set; }
}
