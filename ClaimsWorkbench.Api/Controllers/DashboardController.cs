using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Everything the Dashboard screen uses, under one route prefix: api/dashboard. Read-only.</summary>
[ApiController]
[Route("api/dashboard")]
public class DashboardController(ExposureService exposure) : ControllerBase
{
    /// <summary>KPI cards: totals, counts by status, outstanding exposure per currency.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken ct)
        => Ok(await exposure.GetSummaryAsync(ct));

    /// <summary>Outstanding exposure per market, open claims only.</summary>
    [HttpGet("exposure")]
    public async Task<ActionResult<IReadOnlyList<MarketExposureDto>>> GetExposure(CancellationToken ct)
        => Ok(await exposure.GetExposureByMarketAsync(ct));

    /// <summary>Open claims needing action, with the reasons.</summary>
    [HttpGet("attention")]
    public async Task<ActionResult<IReadOnlyList<AttentionClaimDto>>> GetAttention(CancellationToken ct)
        => Ok(await exposure.GetAttentionAsync(ct));
}
