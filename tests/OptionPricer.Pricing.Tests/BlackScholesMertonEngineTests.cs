using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class BlackScholesMertonEngineTests
{
    private static PricingResult Price(double s, double k, double r, double q, double vol, double years, OptionRight right) =>
        Make.Bsm(years).Price(Make.Option(k, right), Make.Market(s, r, q, vol));

    [Fact]
    public void Matches_hull_textbook_example()
    {
        Assert.Equal(4.76, Price(42, 40, 0.10, 0, 0.20, 0.5, OptionRight.Call).Price, Tolerance.TextbookRounding);
        Assert.Equal(0.81, Price(42, 40, 0.10, 0, 0.20, 0.5, OptionRight.Put).Price, Tolerance.TextbookRounding);
    }

    [Theory]
    [InlineData(42, 40, 0.10, 0.00, 0.20, 0.5, 4.759422392871532, 0.8085993729000922)]
    [InlineData(75, 70, 0.10, 0.05, 0.35, 0.5, 10.649137515710322, 4.086953828635355)]
    [InlineData(100, 100, 0.05, 0.02, 0.25, 1.0, 11.123761928058123, 8.226837047454005)]
    [InlineData(100, 130, 0.03, 0.00, 0.15, 0.25, 0.0007430293425950071, 29.029390155830583)]
    [InlineData(50, 30, -0.005, 0.01, 0.40, 2.0, 21.04891351266819, 2.340484859855467)]
    public void Matches_scipy_reference_prices(double s, double k, double r, double q, double vol, double years, double call, double put)
    {
        Assert.Equal(call, Price(s, k, r, q, vol, years, OptionRight.Call).Price, Tolerance.ReferenceImplementation);
        Assert.Equal(put, Price(s, k, r, q, vol, years, OptionRight.Put).Price, Tolerance.ReferenceImplementation);
    }

    [Fact]
    public void Supports_only_european_options()
    {
        var engine = Make.Bsm(1);
        Assert.True(engine.Supports(Make.Option(100)));
        Assert.False(engine.Supports(Make.Option(100, style: ExerciseStyle.American)));
    }

    [Fact]
    public void Pricing_an_american_option_throws_a_pricing_exception()
    {
        var error = Assert.Throws<PricingException>(() =>
            Make.Bsm(1).Price(Make.Option(100, OptionRight.Put, ExerciseStyle.American), Make.Market(100)));
        Assert.Contains("binomial", error.Message);
    }

    [Fact]
    public void Expired_option_is_rejected() =>
        Assert.Throws<ArgumentException>(() =>
            new BlackScholesMertonEngine(new Actual365Fixed()).Price(Make.Option(100, daysToExpiry: -1), Make.Market(100)));

    [Theory]
    [InlineData(110, OptionRight.Call, 10, 1.0)]
    [InlineData(90, OptionRight.Call, 0, 0.0)]
    [InlineData(90, OptionRight.Put, 10, -1.0)]
    [InlineData(100, OptionRight.Put, 0, -0.5)]
    public void At_expiry_price_is_intrinsic_value(double spot, OptionRight right, double price, double delta)
    {
        var result = new BlackScholesMertonEngine(new Actual365Fixed()).Price(Make.Option(100, right, daysToExpiry: 0), Make.Market(spot));
        Assert.Equal(price, result.Price);
        Assert.Equal(Greeks.DeltaOnly(delta, GreekMethod.Analytical), result.Greeks);
    }

    [Fact]
    public void Real_dates_flow_through_the_day_counter()
    {
        var result = new BlackScholesMertonEngine(new Actual365Fixed()).Price(Make.Option(100, daysToExpiry: 365), Make.Market(100, 0.05, 0.02, 0.25));
        Assert.Equal(11.123761928058123, result.Price, Tolerance.ReferenceImplementation);
    }

    [Theory]
    [InlineData(0.00, BlackScholesMertonEngine.NoDividendName)]
    [InlineData(0.02, BlackScholesMertonEngine.ModelName)]
    public void Result_is_named_by_whether_the_stock_pays_dividends(double dividendYield, string expectedName)
    {
        var result = Price(42, 40, 0.10, dividendYield, 0.20, 0.5, OptionRight.Call);
        Assert.Equal(expectedName, result.ModelName);
        Assert.Null(result.Diagnostics.Steps);
    }

    [Theory]
    [InlineData(OptionRight.Call)]
    [InlineData(OptionRight.Put)]
    public void Analytical_greeks_match_finite_differences(OptionRight right)
    {
        const double s = 100, k = 105, r = 0.04, q = 0.015, vol = 0.30, t = 0.75;
        var greeks = Price(s, k, r, q, vol, t, right).Greeks;
        double P(double spot = s, double rate = r, double volatility = vol, double years = t) => Price(spot, k, rate, q, volatility, years, right).Price;

        Assert.Equal(Numerical.Central(x => P(spot: x), s, 0.01), greeks.Delta, Tolerance.CentralDifference);
        Assert.Equal(Numerical.Second(x => P(spot: x), s, 0.01), greeks.Gamma, Tolerance.SecondDifference);
        Assert.Equal(Numerical.Central(x => P(volatility: x), vol, 1e-4) * 0.01, greeks.Vega, Tolerance.CentralDifference);
        Assert.Equal(Numerical.Central(x => P(rate: x), r, 1e-4) * 0.01, greeks.Rho, Tolerance.CentralDifference);
        Assert.Equal(-Numerical.Central(x => P(years: x), t, 1e-5) / 365.0, greeks.Theta, Tolerance.CentralDifference);
    }
}
