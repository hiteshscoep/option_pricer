using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class BinomialEngineTests
{
    private static PricingResult Price(
        double s, double k, double r, double q, double vol, double years,
        OptionRight right, ExerciseStyle style, int steps = BinomialEngine.DefaultSteps) =>
        Make.Binomial(years, steps).Price(Make.Option(k, right, style), Make.Market(s, r, q, vol));

    [Theory]
    [InlineData(5, 4.488458534725914)]
    [InlineData(30, 4.263426633239532)]
    [InlineData(50, 4.272020747668216)]
    [InlineData(100, 4.278058548145473)]
    [InlineData(500, 4.283021276450367)]
    public void Matches_hull_american_put_example(int steps, double expected) =>
        Assert.Equal(expected, Price(50, 50, 0.10, 0, 0.40, 5.0 / 12, OptionRight.Put, ExerciseStyle.American, steps).Price, Tolerance.ReferenceImplementation);

    [Fact]
    public void American_call_on_dividend_stock_matches_reference_and_beats_european()
    {
        double american = Price(100, 90, 0.05, 0.06, 0.30, 1.0, OptionRight.Call, ExerciseStyle.American, 200).Price;
        double european = Price(100, 90, 0.05, 0.06, 0.30, 1.0, OptionRight.Call, ExerciseStyle.European, 200).Price;

        Assert.Equal(15.959125163186886, american, Tolerance.ReferenceImplementation);
        Assert.Equal(15.54573224746607, european, Tolerance.ReferenceImplementation);
    }

    [Theory]
    [InlineData(42, 40, 0.10, 0.00, 0.20, 0.5, OptionRight.Call)]
    [InlineData(100, 100, 0.05, 0.02, 0.25, 1.0, OptionRight.Put)]
    [InlineData(100, 120, 0.03, 0.01, 0.35, 2.0, OptionRight.Call)]
    public void European_price_converges_to_black_scholes(double s, double k, double r, double q, double vol, double t, OptionRight right)
    {
        double exact = Make.Bsm(t).Price(Make.Option(k, right), Make.Market(s, r, q, vol)).Price;
        double coarse = Math.Abs(Price(s, k, r, q, vol, t, right, ExerciseStyle.European, 25).Price - exact);
        double fine = Math.Abs(Price(s, k, r, q, vol, t, right, ExerciseStyle.European, 1000).Price - exact);

        Assert.True(fine < Tolerance.ConvergedTree, $"error {fine} at 1000 steps");
        Assert.True(fine < coarse, $"no improvement: {coarse} -> {fine}");
    }

    [Fact]
    public void American_call_without_dividends_equals_european()
    {
        var american = Price(100, 95, 0.05, 0, 0.25, 1.0, OptionRight.Call, ExerciseStyle.American);
        var european = Price(100, 95, 0.05, 0, 0.25, 1.0, OptionRight.Call, ExerciseStyle.European);

        Assert.Equal(european.Price, american.Price, Tolerance.SameComputation);
        Assert.Contains(american.Diagnostics.Notes, note => note.Contains("never optimal"));
    }

    [Fact]
    public void Tree_greeks_are_close_to_analytical_greeks()
    {
        var tree = Price(100, 100, 0.05, 0.02, 0.25, 1.0, OptionRight.Call, ExerciseStyle.European, 1000).Greeks;
        var exact = Make.Bsm(1.0).Price(Make.Option(100), Make.Market(100, 0.05, 0.02, 0.25)).Greeks;

        Assert.Equal(exact.Delta, tree.Delta, Tolerance.TreeFirstOrderGreek);
        Assert.Equal(exact.Gamma, tree.Gamma, Tolerance.TreeSecondOrderGreek);
        Assert.Equal(exact.Vega, tree.Vega, Tolerance.TreeFirstOrderGreek);
        Assert.Equal(exact.Theta, tree.Theta, Tolerance.TreeSecondOrderGreek);
        Assert.Equal(exact.Rho, tree.Rho, Tolerance.TreeFirstOrderGreek);
        Assert.Equal(GreekMethod.Tree, tree.Method);
    }

    [Fact]
    public void Two_step_tree_still_produces_sensible_greeks()
    {
        var greeks = Price(100, 100, 0.05, 0, 0.25, 1.0, OptionRight.Call, ExerciseStyle.European, BinomialEngine.MinSteps).Greeks;
        Assert.InRange(greeks.Delta, 0, 1);
        Assert.True(greeks.Gamma > 0);
        Assert.True(greeks.Theta < 0);
    }

    [Fact]
    public void Reports_model_and_steps()
    {
        var result = Price(42, 40, 0.10, 0, 0.20, 0.5, OptionRight.Call, ExerciseStyle.European, 300);
        Assert.Equal(300, result.Diagnostics.Steps);
        Assert.Equal(BinomialEngine.ModelName, result.ModelName);
    }

    [Fact]
    public void At_expiry_price_is_intrinsic_value()
    {
        var result = new BinomialEngine(new Actual365Fixed()).Price(Make.Option(100, OptionRight.Put, ExerciseStyle.American, 0), Make.Market(90));
        Assert.Equal(10, result.Price);
        Assert.Equal(-1, result.Greeks.Delta);
    }

    [Fact]
    public void Too_few_steps_for_the_volatility_is_rejected() =>
        Assert.Throws<PricingException>(() => Price(100, 100, 0.10, 0, 0.001, 1.0, OptionRight.Call, ExerciseStyle.European, 2));

    [Theory]
    [InlineData(BinomialEngine.MinSteps - 1)]
    [InlineData(BinomialEngine.MaxSteps + 1)]
    public void Step_count_outside_range_is_rejected(int steps) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new BinomialEngine(new Actual365Fixed(), steps));
}
