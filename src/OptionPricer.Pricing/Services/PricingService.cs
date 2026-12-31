using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed record PricingRequest(VanillaOption Option, MarketSnapshot Market, PricingModel Model, int Steps = BinomialEngine.DefaultSteps);

public sealed record PricingSummary(PricingResult Tree, PricingResult? Formula, ConvergenceSeries? Convergence)
{
    public double? TreeMinusFormula => Formula is null ? null : Tree.Price - Formula.Price;
}

public interface IPricingService
{
    PricingResult Price(PricingRequest request);

    PricingSummary Summarize(PricingRequest request);

    ImpliedVolatilityResult ImpliedVolatility(PricingRequest request, double marketPrice);

    BinomialTree Tree(PricingRequest request);

    ConvergenceSeries Convergence(PricingRequest request);
}

public sealed class PricingService(
    IPricingEngineFactory engines,
    ILatticeBuilder lattices,
    IImpliedVolatilitySolver volatilitySolver,
    IConvergenceAnalyzer convergence) : IPricingService
{
    public PricingResult Price(PricingRequest request) =>
        EngineFor(request).Price(request.Option, request.Market);

    public PricingSummary Summarize(PricingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var tree = engines.Create(PricingModel.Binomial, request.Steps).Price(request.Option, request.Market);
        var formula = engines.Create(PricingModel.BlackScholesMerton);
        if (!formula.Supports(request.Option))
            return new PricingSummary(tree, null, null);

        return new PricingSummary(
            tree,
            formula.Price(request.Option, request.Market),
            convergence.Analyze(request.Option, request.Market, Math.Min(request.Steps, ConvergenceAnalyzer.MaxSteps)));
    }

    public ImpliedVolatilityResult ImpliedVolatility(PricingRequest request, double marketPrice) =>
        volatilitySolver.Solve(EngineFor(request), request.Option, request.Market, marketPrice);

    public BinomialTree Tree(PricingRequest request) =>
        lattices.Build(request.Option, request.Market, request.Steps);

    public ConvergenceSeries Convergence(PricingRequest request) =>
        convergence.Analyze(request.Option, request.Market, request.Steps);

    private IPricingEngine EngineFor(PricingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return engines.Create(request.Model, request.Steps);
    }
}
