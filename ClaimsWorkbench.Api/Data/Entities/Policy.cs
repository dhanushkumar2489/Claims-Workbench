namespace ClaimsWorkbench.Api.Data;

/// <summary>An insurance policy. Its Market and Currency apply to all of its claims. Maps to dbo.Policies.</summary>
public class Policy
{
    public int Id { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int ClaimantId { get; set; }
    public string Market { get; set; } = string.Empty;
    public ClaimType ProductType { get; set; }
    public string Currency { get; set; } = string.Empty;
    public decimal CoverageLimit { get; set; }
    public decimal Excess { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public Claimant Claimant { get; set; } = null!;
    public List<Claim> Claims { get; set; } = [];
}
