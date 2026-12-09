using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>
/// Everything the Claims list and Claim detail screens use, under one route prefix: api/claims.
/// HTTP concerns only. Rules and queries live in the services.
/// </summary>
[ApiController]
[Route("api/claims")]
public class ClaimsController(
    ClaimService claims,
    DocumentService documents,
    CommunicationService communications) : ControllerBase
{
    // ---------------------------------------------------------------- claims
    /// <summary>Search, filter, sort and page claims.</summary>
    /// <remarks>Example: GET /api/claims?search=CLM&amp;status=UnderReview&amp;market=Spain&amp;sortBy=estimatedAmount&amp;sortDir=desc&amp;page=1&amp;pageSize=10</remarks>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ClaimListItemDto>>> Search([FromQuery] ClaimQuery query, CancellationToken ct)
        => Ok(await claims.SearchAsync(query, ct));

    /// <summary>Full claim, including claimant, policy, liability and timeline.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimDetailDto>> GetById(int id, CancellationToken ct)
    {
        var claim = await claims.GetByIdAsync(id, ct);
        return claim is null ? NotFound() : Ok(claim);
    }

    /// <summary>
    /// Change a claim's status. Body: { "newStatus": "Approved", "comment": "...", "version": 2 }.
    /// 200 returns the updated claim. 400 means validation failed. 404 means the claim doesn't exist.
    /// 409 means the transition isn't allowed (code InvalidTransition) or the version is stale (code StaleVersion).
    /// </summary>
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<ClaimDetailDto>> ChangeStatus(int id, [FromBody] ChangeStatusRequest request, CancellationToken ct)
        => this.ToActionResult(await claims.ChangeStatusAsync(id, request, ct));

    // ---------------------------------------------------------------- documents

    /// <summary>Documents attached to a claim, newest first.</summary>
    [HttpGet("{id:int}/documents")]
    public async Task<ActionResult<IReadOnlyList<ClaimDocumentDto>>> GetDocuments(int id, CancellationToken ct)
        => this.ToActionResult(await documents.ListAsync(id, ct));

    /// <summary>
    /// Upload one document (multipart/form-data, field name "file").
    /// 201 returns the new document. 400 means no file, too large, or a disallowed type. 404 means the claim doesn't exist.
    /// </summary>
    [HttpPost("{id:int}/documents")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ClaimDocumentDto>> UploadDocument(int id, IFormFile? file, CancellationToken ct)
    {
        var result = await documents.UploadAsync(id, file, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(DownloadDocument), new { id, documentId = result.Value!.Id }, result.Value)
            : this.ToActionResult(result);
    }

    /// <summary>Download a document, with its original file name.</summary>
    [HttpGet("{id:int}/documents/{documentId:int}")]
    public async Task<IActionResult> DownloadDocument(int id, int documentId, CancellationToken ct)
    {
        var result = await documents.OpenAsync(id, documentId, ct);
        if (!result.IsSuccess) return this.ToActionResult(result).Result!;

        var file = result.Value!;
        return PhysicalFile(file.FullPath, file.ContentType, file.FileName);
    }

    // ---------------------------------------------------------------- communications

    /// <summary>Communications logged on a claim, newest first.</summary>
    [HttpGet("{id:int}/communications")]
    public async Task<ActionResult<IReadOnlyList<CommunicationDto>>> GetCommunications(int id, CancellationToken ct)
        => this.ToActionResult(await communications.ListAsync(id, ct));

    /// <summary>
    /// Log a message to or from the claimant or a partner repairer.
    /// Body: { "direction": "Outbound", "recipientType": "Repairer", "repairerName": "...", "subject": "...", "body": "..." }.
    /// </summary>
    [HttpPost("{id:int}/communications")]
    public async Task<ActionResult<CommunicationDto>> CreateCommunication(int id, [FromBody] CreateCommunicationRequest request, CancellationToken ct)
    {
        var result = await communications.CreateAsync(id, request, ct);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : this.ToActionResult(result);
    }

    // ---------------------------------------------------------------- lookups

    /// <summary>Distinct markets, for the list filter dropdown.</summary>
    [HttpGet("markets")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetMarkets(CancellationToken ct)
        => Ok(await claims.GetMarketsAsync(ct));

    /// <summary>The fixed list of partner repairers, optionally for one market (?market=Germany).</summary>
    [HttpGet("repairers")]
    public ActionResult<IReadOnlyList<RepairerDto>> GetRepairers([FromQuery] string? market)
        => Ok(PartnerRepairers.ForMarket(market));
}
