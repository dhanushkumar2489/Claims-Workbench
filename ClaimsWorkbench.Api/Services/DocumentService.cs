using ClaimsWorkbench.Api.Data;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Claim documents: upload, list, download. Files go on local disk (Documents:StoragePath), and the metadata
/// goes in dbo.ClaimDocuments.
///
/// Upload safety:
///   - The size limit and the extension whitelist are checked before anything is written.
///   - The file is stored under a new GUID name. The user's file name never becomes a path,
///     so path traversal ("..\..\x") and name clashes can't happen.
///   - The content type is worked out from the extension, not taken from the client.
///
/// Write order (failure handling): the file is written first, then the DB row and the timeline event are saved
/// in one SaveChanges. If the DB save fails, the file is deleted again, so there are no orphaned files and
/// no rows pointing at missing files.
///
/// Uploading a document does NOT change Claims.UpdatedAt or Claims.Version. A document is not a change to the
/// claim itself, so a user editing the status is not hit by a 409 because someone attached a photo.
/// It also keeps the dashboard's "DaysInStatus" (computed from UpdatedAt) correct.
/// </summary>
public class DocumentService(
    ClaimsDbContext db,
    CurrentUser currentUser,
    IOptions<DocumentOptions> options,
    IWebHostEnvironment env,
    ILogger<DocumentService> logger)
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();
    private readonly DocumentOptions _opt = options.Value;

    private string StorageRoot => Path.GetFullPath(Path.Combine(env.ContentRootPath, _opt.StoragePath));

    public async Task<ServiceResult<IReadOnlyList<ClaimDocumentDto>>> ListAsync(int claimId, CancellationToken ct)
    {
        if (!await db.Claims.AnyAsync(c => c.Id == claimId, ct))
            return ServiceResult<IReadOnlyList<ClaimDocumentDto>>.Fail(ServiceError.NotFound, $"Claim {claimId} was not found.");

        var docs = await db.ClaimDocuments.AsNoTracking()
            .Where(d => d.ClaimId == claimId)
            .OrderByDescending(d => d.UploadedAt).ThenByDescending(d => d.Id)
            .Select(d => new ClaimDocumentDto(d.Id, d.OriginalFileName, d.ContentType, d.SizeBytes, d.UploadedBy, d.UploadedAt))
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<ClaimDocumentDto>>.Ok(docs);
    }

    public async Task<ServiceResult<ClaimDocumentDto>> UploadAsync(int claimId, IFormFile? file, CancellationToken ct)
    {
        // ---- validate (nothing written yet) ----
        if (file is null || file.Length == 0)
            return ServiceResult<ClaimDocumentDto>.Fail(ServiceError.Validation, "Choose a file to upload.");

        if (file.Length > _opt.MaxFileSizeBytes)
            return ServiceResult<ClaimDocumentDto>.Fail(ServiceError.Validation,
                $"File is too large ({file.Length / 1024.0 / 1024.0:N1} MB). The maximum is {_opt.MaxFileSizeBytes / 1024 / 1024} MB.");

        var originalName = Path.GetFileName(file.FileName).Trim();   // strips any client-supplied folder path
        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        if (string.IsNullOrEmpty(extension) || !_opt.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return ServiceResult<ClaimDocumentDto>.Fail(ServiceError.Validation,
                $"File type '{extension}' is not allowed. Allowed: {string.Join(", ", _opt.AllowedExtensions)}.");

        if (originalName.Length > 255) originalName = originalName[..(255 - extension.Length)] + extension;

        var claim = await db.Claims.AsNoTracking().Where(c => c.Id == claimId)
            .Select(c => new { c.Id }).SingleOrDefaultAsync(ct);
        if (claim is null)
            return ServiceResult<ClaimDocumentDto>.Fail(ServiceError.NotFound, $"Claim {claimId} was not found.");

        // ---- 1. write the file under a GUID name ----
        Directory.CreateDirectory(StorageRoot);
        var storedName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(StorageRoot, storedName);

        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(target, ct);
        }

        // ---- 2. save the metadata and the timeline event together, and undo the file if this fails ----
        var now = DateTime.UtcNow;
        var doc = new ClaimDocument
        {
            ClaimId = claimId,
            OriginalFileName = originalName,
            StoredFileName = storedName,
            ContentType = ContentTypes.TryGetContentType(originalName, out var ctType) ? ctType : "application/octet-stream",
            SizeBytes = file.Length,
            UploadedBy = currentUser.Name,
            UploadedAt = now
        };
        db.ClaimDocuments.Add(doc);
        db.ClaimEvents.Add(new ClaimEvent
        {
            ClaimId = claimId,
            EventType = ClaimEventType.DocumentUploaded,
            Comment = $"Uploaded {originalName}",
            PerformedBy = currentUser.Name,
            OccurredAt = now
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            TryDelete(fullPath);
            throw;   // a real fault: the exception middleware (step 8) turns it into a 500 ProblemDetails
        }

        return ServiceResult<ClaimDocumentDto>.Ok(
            new ClaimDocumentDto(doc.Id, doc.OriginalFileName, doc.ContentType, doc.SizeBytes, doc.UploadedBy, doc.UploadedAt));
    }

    /// <summary>Opens a document for download. The caller (the controller) streams and disposes it.</summary>
    public async Task<ServiceResult<DocumentDownload>> OpenAsync(int claimId, int documentId, CancellationToken ct)
    {
        var doc = await db.ClaimDocuments.AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == documentId && d.ClaimId == claimId, ct);
        if (doc is null)
            return ServiceResult<DocumentDownload>.Fail(ServiceError.NotFound, $"Document {documentId} was not found on claim {claimId}.");

        var fullPath = Path.Combine(StorageRoot, doc.StoredFileName);
        if (!File.Exists(fullPath))
        {
            logger.LogError("Document {DocumentId} row exists but file {StoredFileName} is missing from {StorageRoot}.",
                doc.Id, doc.StoredFileName, StorageRoot);
            return ServiceResult<DocumentDownload>.Fail(ServiceError.NotFound, "The file for this document is missing from storage.");
        }

        return ServiceResult<DocumentDownload>.Ok(new DocumentDownload(fullPath, doc.ContentType, doc.OriginalFileName));
    }

    private void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) { logger.LogWarning(ex, "Could not delete orphaned upload {Path}.", path); }
    }
}

/// <summary>What the controller needs to stream a file back.</summary>
public record DocumentDownload(string FullPath, string ContentType, string FileName);
