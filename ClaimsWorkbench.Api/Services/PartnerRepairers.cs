using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// The fixed list of partner repairers, one per market. Kept in code because the list is small and rarely changes.
/// A real system would hold it in a table with an admin screen (see README "Known gaps").
/// Contact details are fictitious.
/// </summary>
public static class PartnerRepairers
{
    public static readonly IReadOnlyList<RepairerDto> All =
    [
        new("Northgate Auto Body Ltd",    "United Kingdom", "repairs@northgate-autobody.example.com", "+44 113 496 0001"),
        new("Liffey Motor Repairs",       "Ireland",        "jobs@liffey-motor.example.com",          "+353 1 555 0002"),
        new("Rheinland Karosserie GmbH",  "Germany",        "auftrag@rheinland-karosserie.example.com","+49 221 555 0003"),
        new("Garage Lumiere Carrosserie", "France",         "atelier@garage-lumiere.example.com",     "+33 4 55 50 00 04"),
        new("Talleres Iberia",            "Spain",          "taller@talleres-iberia.example.com",     "+34 91 555 0005"),
        new("Delta Autoschade BV",        "Netherlands",    "schade@delta-autoschade.example.com",    "+31 20 555 0006"),
    ];

    public static IReadOnlyList<RepairerDto> ForMarket(string? market) =>
        string.IsNullOrWhiteSpace(market)
            ? All
            : All.Where(r => string.Equals(r.Market, market, StringComparison.OrdinalIgnoreCase)).ToList();

    public static RepairerDto? Find(string name, string market) =>
        All.FirstOrDefault(r =>
            string.Equals(r.Name, name.Trim(), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(r.Market, market, StringComparison.OrdinalIgnoreCase));
}
