using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class PricingEngineFactoryTests
{
    private readonly PricingEngineFactory _factory = new(new Actual365Fixed());

    [Fact]
    public void Creates_each_model()
    {
        Assert.IsType<BlackScholesMertonEngine>(_factory.Create(PricingModel.BlackScholesMerton));
        Assert.Equal(250, Assert.IsType<BinomialEngine>(_factory.Create(PricingModel.Binomial, 250)).Steps);
    }

    [Fact]
    public void Creates_all_models() =>
        Assert.Equal(Enum.GetValues<PricingModel>(), _factory.CreateAll().Select(engine => engine.Model));

    [Fact]
    public void Rejects_unknown_model() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _factory.Create((PricingModel)99));

    [Theory]
    [InlineData(ExerciseStyle.European, PricingModel.BlackScholesMerton)]
    [InlineData(ExerciseStyle.American, PricingModel.Binomial)]
    public void Prefers_the_exact_model_when_it_applies(ExerciseStyle style, PricingModel expected) =>
        Assert.Equal(expected, _factory.PreferredModel(Make.Option(100, style: style)));
}

public class ConvergenceAnalyzerTests
{
    private readonly ConvergenceAnalyzer _analyzer = new(new PricingEngineFactory(new Actual365Fixed()));
    private static readonly MarketSnapshot Market = Make.Market(100, 0.05, 0.02, 0.25);

    [Fact]
    public void Samples_increasing_step_counts_up_to_the_maximum()
    {
        var series = _analyzer.Analyze(Make.Option(100, daysToExpiry: 365), Market, 200);
        var steps = series.Points.Select(point => point.Steps).ToArray();

        Assert.InRange(steps.Length, 2, ConvergenceAnalyzer.PointCount);
        Assert.Equal(steps.OrderBy(s => s).Distinct(), steps);
        Assert.Equal(200, steps[^1]);
    }

    [Fact]
    public void European_series_converges_to_the_analytical_price()
    {
        var series = _analyzer.Analyze(Make.Option(100, daysToExpiry: 365), Market, 400);
        Assert.Equal(11.123761928058123, series.AnalyticalPrice!.Value, Tolerance.ReferenceImplementation);
        Assert.Equal(series.AnalyticalPrice.Value, series.Points[^1].Price, Tolerance.ConvergedTree);
    }

    [Fact]
    public void American_series_has_no_analytical_reference() =>
        Assert.Null(_analyzer.Analyze(Make.Option(100, OptionRight.Put, ExerciseStyle.American, 365), Market, 100).AnalyticalPrice);

    [Theory]
    [InlineData(1)]
    [InlineData(ConvergenceAnalyzer.MaxSteps + 1)]
    public void Rejects_step_limits_outside_range(int maxSteps) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _analyzer.Analyze(Make.Option(100, daysToExpiry: 365), Market, maxSteps));
}

public class PricingServiceTests
{
    private readonly IPricingService _service = Make.Service();
    private static readonly MarketSnapshot Market = Make.Market(100, 0.05, 0.02, 0.25);

    private static PricingRequest Request(ExerciseStyle style = ExerciseStyle.European, PricingModel model = PricingModel.BlackScholesMerton, int steps = 200) =>
        new(Make.Option(100, OptionRight.Put, style, 365), Market, model, steps);

    [Fact]
    public void Prices_with_the_requested_model() =>
        Assert.Equal(BinomialEngine.ModelName, _service.Price(Request(model: PricingModel.Binomial)).ModelName);

    [Fact]
    public void European_summary_has_formula_tree_and_convergence()
    {
        var summary = _service.Summarize(Request(steps: 300));

        Assert.Equal(BlackScholesMertonEngine.ModelName, summary.Formula!.ModelName);
        Assert.Equal(300, summary.Tree.Diagnostics.Steps);
        Assert.Equal(300, summary.Convergence!.Points[^1].Steps);
        Assert.Equal(summary.Tree.Price - summary.Formula.Price, summary.TreeMinusFormula!.Value, Tolerance.SameComputation);
        Assert.True(Math.Abs(summary.TreeMinusFormula.Value) < Tolerance.ConvergedTree);
    }

    [Fact]
    public void American_summary_has_only_the_tree_price()
    {
        var summary = _service.Summarize(Request(ExerciseStyle.American));

        Assert.Null(summary.Formula);
        Assert.Null(summary.Convergence);
        Assert.Null(summary.TreeMinusFormula);
        Assert.True(summary.Tree.Price > 0);
    }

    [Fact]
    public void Summary_caps_convergence_at_the_analyzer_limit() =>
        Assert.Equal(ConvergenceAnalyzer.MaxSteps, _service.Summarize(Request(steps: 2000)).Convergence!.Points[^1].Steps);

    [Fact]
    public void Implied_volatility_round_trips_a_service_price()
    {
        double price = _service.Price(Request()).Price;
        var result = _service.ImpliedVolatility(Request() with { Market = Market.WithVolatility(0.6) }, price);
        Assert.Equal(0.25, result.Volatility!.Value, Tolerance.RoundTripVolatility);
    }

    [Fact]
    public void Tree_root_matches_a_binomial_price_with_the_same_steps()
    {
        var request = Request(ExerciseStyle.American, PricingModel.Binomial, 10);
        Assert.Equal(_service.Price(request).Price, _service.Tree(request).RootValue, Tolerance.SameComputation);
    }

    [Fact]
    public void Convergence_uses_the_request_steps_as_the_maximum() =>
        Assert.Equal(120, _service.Convergence(Request(steps: 120)).Points[^1].Steps);
}
