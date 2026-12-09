namespace ClaimsWorkbench.Api.Data;

/// <summary>
/// Metadata for an uploaded file. The file itself is stored on disk in uploads/ under
/// <see cref="StoredFileName"/> (a GUID), never under the user-supplied name. Maps to dbo.ClaimDocuments.
/// </summary>
public class ClaimDocument
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }

    public Claim Claim { get; set; } = null!;
}
