namespace ClaimsWorkbench.Api.Services;

/// <summary>"Currency" section of appsettings.json.</summary>
public class CurrencyOptions
{
    public const string Section = "Currency";

    /// <summary>All dashboard totals are converted into this currency.</summary>
    public string ReportingCurrency { get; set; } = "EUR";

    /// <summary>
    /// How many units of ReportingCurrency one unit of each currency is worth, e.g. "GBP": 1.17 means 1 GBP = 1.17 EUR.
    /// These are fixed, indicative rates for reporting only. Claim amounts themselves are never converted or stored converted.
    /// </summary>
    public Dictionary<string, decimal> Rates { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Converts amounts into the reporting currency, using the fixed rates from configuration.
/// This keeps it simple: no live FX feed, and no historical rates. Swapping in a rate provider
/// would only change this class (see README "Known gaps").
/// </summary>
public class CurrencyConverter
{
    private readonly Dictionary<string, decimal> _rates;

    public string ReportingCurrency { get; }

    public CurrencyConverter(Microsoft.Extensions.Options.IOptions<CurrencyOptions> options)
    {
        var opt = options.Value;

        var invalid = opt.Rates.Where(r => r.Value <= 0).Select(r => r.Key).ToList();
        if (invalid.Count > 0)
            throw new InvalidOperationException(
                $"Currency:Rates must be positive. Check: {string.Join(", ", invalid)}.");

        ReportingCurrency = opt.ReportingCurrency.ToUpperInvariant();
        _rates = new Dictionary<string, decimal>(opt.Rates, StringComparer.OrdinalIgnoreCase)
        {
            [ReportingCurrency] = 1m   // the reporting currency always converts 1:1
        };
    }

    /// <summary>Converts an amount to the reporting currency, rounded to 2 decimals.</summary>
    /// <exception cref="InvalidOperationException">No rate is configured for <paramref name="currency"/>.</exception>
    public decimal ToReporting(decimal amount, string currency)
    {
        if (!_rates.TryGetValue(currency.Trim(), out var rate))
            throw new InvalidOperationException(
                $"No exchange rate configured for '{currency}'. Add it under Currency:Rates in appsettings.json.");

        return Math.Round(amount * rate, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The smallest local-currency amount that could be worth <paramref name="reportingAmount"/> in any
    /// configured currency. Use it as a safe SQL pre-filter before an exact converted check.
    /// </summary>
    public decimal LowestLocalAmountFor(decimal reportingAmount) =>
        _rates.Values.Where(r => r > 0).Select(r => reportingAmount / r).DefaultIfEmpty(reportingAmount).Min();
}
