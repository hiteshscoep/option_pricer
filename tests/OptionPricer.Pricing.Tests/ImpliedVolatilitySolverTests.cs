using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class ImpliedVolatilitySolverTests
{
    private const double MeaningfulVegaPerVolPoint = 1e-4;

    private static ImpliedVolatilityResult Solve(IPricingEngine engine, VanillaOption option, MarketSnapshot market, double price, double years) =>
        new ImpliedVolatilitySolver(new FixedYearFraction(years)).Solve(engine, option, market, price);

    public static IEnumerable<object[]> Grid =>
        from moneyness in new[] { 0.8, 0.9, 1.0, 1.1, 1.2 }
        from years in new[] { 0.1, 0.5, 2.0 }
        from volatility in new[] { 0.1, 0.3, 0.7 }
        from right in Enum.GetValues<OptionRight>()
        select new object[] { moneyness, years, volatility, right };

    [Theory, MemberData(nameof(Grid))]
    public void Recovers_the_volatility_used_to_price(double moneyness, double years, double volatility, OptionRight right)
    {
        var option = Make.Option(100 * moneyness, right);
        var market = Make.Market(100, 0.03, 0.01, volatility);
        double price = Make.Bsm(years).Price(option, market).Price;

        var result = Solve(Make.Bsm(years), option, market.WithVolatility(0.5), price, years);
        var repriced = Make.Bsm(years).Price(option, market.WithVolatility(result.Volatility!.Value));

        Assert.True(result.Succeeded, result.FailureReason);
        Assert.Equal(price, repriced.Price, Tolerance.ReferenceImplementation);
        if (repriced.Greeks.Vega > MeaningfulVegaPerVolPoint)
            Assert.Equal(volatility, result.Volatility.Value, Tolerance.RoundTripVolatility);
    }

    [Fact]
    public void Hull_price_implies_twenty_percent_volatility()
    {
        var result = Solve(Make.Bsm(0.5), Make.Option(40), Make.Market(42, 0.10), 4.759422392871532, 0.5);
        Assert.Equal(0.20, result.Volatility!.Value, Tolerance.RoundTripVolatility);
        Assert.Equal(ImpliedVolatilityMethod.NewtonRaphson, result.Method);
    }

    [Fact]
    public void Falls_back_to_brent_when_vega_is_unavailable()
    {
        var result = Solve(new ZeroVegaEngine(Make.Bsm(0.5)), Make.Option(40), Make.Market(42, 0.10), 4.759422392871532, 0.5);
        Assert.Equal(ImpliedVolatilityMethod.Brent, result.Method);
        Assert.Equal(0.20, result.Volatility!.Value, Tolerance.RoundTripVolatility);
    }

    [Fact]
    public void Solves_american_options_with_the_tree()
    {
        var put = Make.Option(50, OptionRight.Put, ExerciseStyle.American);
        var engine = Make.Binomial(5.0 / 12, 200);
        double price = engine.Price(put, Make.Market(50, 0.10, 0, 0.40)).Price;

        var result = Solve(engine, put, Make.Market(50, 0.10), price, 5.0 / 12);
        Assert.Equal(0.40, result.Volatility!.Value, 1e-6);
    }

    [Theory]
    [InlineData(0.0001, "minimum")]
    [InlineData(99.9, "above")]
    [InlineData(0, "positive")]
    [InlineData(double.NaN, "positive")]
    public void Reports_why_a_price_has_no_implied_volatility(double price, string reason)
    {
        var result = Solve(Make.Bsm(1), Make.Option(50), Make.Market(100), price, 1);
        Assert.False(result.Succeeded);
        Assert.Contains(reason, result.FailureReason);
    }

    [Fact]
    public void Fails_for_an_option_expiring_today()
    {
        var result = Solve(Make.Bsm(0), Make.Option(100, daysToExpiry: 0), Make.Market(100), 1, 0);
        Assert.False(result.Succeeded);
    }

    private sealed class ZeroVegaEngine(IPricingEngine inner) : IPricingEngine
    {
        public PricingModel Model => inner.Model;

        public string Name => inner.Name;

        public bool Supports(VanillaOption option) => inner.Supports(option);

        public PricingResult Price(VanillaOption option, MarketSnapshot market)
        {
            var result = inner.Price(option, market);
            var g = result.Greeks;
            return new PricingResult(result.Price, new Greeks(g.Delta, g.Gamma, 0, g.Theta, g.Rho, g.Method), result.ModelName, result.Diagnostics);
        }
    }
}
