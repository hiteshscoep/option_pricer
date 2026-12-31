using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed record ConvergencePoint(int Steps, double Price);

public sealed record ConvergenceSeries(IReadOnlyList<ConvergencePoint> Points, double? AnalyticalPrice);

public interface IConvergenceAnalyzer
{
    ConvergenceSeries Analyze(VanillaOption option, MarketSnapshot market, int maxSteps);
}

public sealed class ConvergenceAnalyzer(IPricingEngineFactory engines) : IConvergenceAnalyzer
{
    public const int MaxSteps = 1000;
    public const int PointCount = 40;

    private readonly IPricingEngineFactory _engines = engines ?? throw new ArgumentNullException(nameof(engines));

    public ConvergenceSeries Analyze(VanillaOption option, MarketSnapshot market, int maxSteps)
    {
        if (maxSteps is < BinomialEngine.MinSteps or > MaxSteps)
            throw new ArgumentOutOfRangeException(nameof(maxSteps), maxSteps, $"Convergence analysis supports {BinomialEngine.MinSteps} to {MaxSteps} steps.");

        var points = StepCounts(maxSteps)
            .Select(steps => new ConvergencePoint(steps, _engines.Create(PricingModel.Binomial, steps).Price(option, market).Price))
            .ToArray();

        var analytical = _engines.Create(PricingModel.BlackScholesMerton);
        double? reference = analytical.Supports(option) ? analytical.Price(option, market).Price : null;

        return new ConvergenceSeries(points, reference);
    }

    private static IEnumerable<int> StepCounts(int maxSteps) =>
        Enumerable.Range(1, PointCount)
            .Select(i => Math.Max(BinomialEngine.MinSteps, (int)Math.Round((double)i * maxSteps / PointCount)))
            .Distinct();
}
