namespace ClaimsWorkbench.Api.Data;

/// <summary>The policyholder who reports a claim. Maps to dbo.Claimants.</summary>
public class Claimant
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }

    public List<Policy> Policies { get; set; } = [];
}
