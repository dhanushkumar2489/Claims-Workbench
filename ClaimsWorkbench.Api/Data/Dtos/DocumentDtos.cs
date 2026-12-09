namespace ClaimsWorkbench.Api.Data;

/// <summary>Document metadata. The stored (GUID) file name is never exposed.</summary>
public record ClaimDocumentDto(
    int Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string UploadedBy,
    DateTime UploadedAt);
