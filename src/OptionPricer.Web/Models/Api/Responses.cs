using OptionPricer.Domain;
using OptionPricer.Pricing;

namespace OptionPricer.Web.Models.Api;

public sealed record PricingResponse(
    string Model,
    double Price,
    Greeks Greeks,
    int? Steps,
    double ElapsedMilliseconds,
    IReadOnlyList<string> Notes)
{
    public static PricingResponse From(PricingResult result) => new(
        result.ModelName,
        result.Price,
        result.Greeks,
        result.Diagnostics.Steps,
        result.Diagnostics.Elapsed.TotalMilliseconds,
        result.Diagnostics.Notes);
}

public sealed record TreeResponse(
    int Steps,
    double Up,
    double Down,
    double UpProbability,
    double RootValue,
    IReadOnlyList<IReadOnlyList<LatticeNode>> Levels)
{
    public static TreeResponse From(BinomialTree tree) => new(
        tree.Parameters.Steps,
        tree.Parameters.Up,
        tree.Parameters.Down,
        tree.Parameters.UpProbability,
        tree.RootValue,
        tree.Levels);
}

public sealed record SummaryResponse(PricingResponse Tree, PricingResponse? Formula, double? TreeMinusFormula, ConvergenceSeries? Convergence)
{
    public static SummaryResponse From(PricingSummary summary) => new(
        PricingResponse.From(summary.Tree),
        summary.Formula is null ? null : PricingResponse.From(summary.Formula),
        summary.TreeMinusFormula,
        summary.Convergence);
}
