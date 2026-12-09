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
public class ClaimsController(ClaimService claims) : ControllerBase
{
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

    /// <summary>Distinct markets, for the list filter dropdown.</summary>
    [HttpGet("markets")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetMarkets(CancellationToken ct)
        => Ok(await claims.GetMarketsAsync(ct));
}
