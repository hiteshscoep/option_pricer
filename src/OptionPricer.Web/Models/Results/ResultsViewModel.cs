using System.Text.Json;
using OptionPricer.Pricing;

namespace OptionPricer.Web.Models.Results;

public sealed class ResultsViewModel(OptionInput input, PricingSummary summary)
{
    public OptionInput Input { get; } = input;

    public PricingSummary Summary { get; } = summary;

    public string InputJson => JsonSerializer.Serialize(Input.ToRouteValues());

    public ConvergenceChart? Chart { get; } = summary.Convergence is { } series ? ConvergenceChart.From(series) : null;

    public string Description =>
        $"{Input.Style} {Input.Right.ToString().ToLowerInvariant()} · spot {Input.Spot:G} · strike {Input.Strike:G} · {Input.DaysToExpiry} days · " +
        $"volatility {Input.VolatilityPercent:G}% · rate {Input.RatePercent:G}% · dividend yield {Input.DividendYieldPercent:G}%";

    public string? FormulaExplanation => Summary.Formula is null
        ? null
        : Input.DividendYieldPercent == 0
            ? "No dividends, so the original Black-Scholes formula applies."
            : $"Merton's extension of Black-Scholes for a {Input.DividendYieldPercent:G}% dividend yield.";
}
