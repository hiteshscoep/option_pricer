using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class VanillaOptionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Rejects_invalid_strike(double strike) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Make.Option(strike));

    [Fact]
    public void Exposes_right_and_style_helpers()
    {
        var option = Make.Option(100, OptionRight.Put, ExerciseStyle.American);
        Assert.False(option.IsCall);
        Assert.True(option.IsAmerican);
    }

    [Fact]
    public void With_style_changes_only_the_exercise_style() =>
        Assert.Equal(Make.Option(100, OptionRight.Put, ExerciseStyle.American), Make.Option(100, OptionRight.Put).WithStyle(ExerciseStyle.American));
}

public class MarketSnapshotTests
{
    [Fact]
    public void Stores_valid_inputs()
    {
        var market = new MarketSnapshot(Make.Today, 42, 0.10, 0.02, 0.20);
        Assert.Equal((Make.Today, 42.0, 0.10, 0.02, 0.20), (market.ValuationDate, market.Spot, market.Rate, market.DividendYield, market.Volatility));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Rejects_invalid_spot(double spot) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Make.Market(spot));

    [Theory]
    [InlineData(0)]
    [InlineData(-0.2)]
    [InlineData(double.NaN)]
    public void Rejects_invalid_volatility(double volatility) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Make.Market(100, volatility: volatility));

    [Theory]
    [InlineData(double.NaN, 0)]
    [InlineData(double.NegativeInfinity, 0)]
    [InlineData(0.05, double.NaN)]
    [InlineData(0.05, double.PositiveInfinity)]
    public void Rejects_non_finite_rate_or_dividend_yield(double rate, double dividendYield) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Make.Market(100, rate, dividendYield));

    [Fact]
    public void Allows_negative_rate_and_dividend_yield()
    {
        var market = Make.Market(100, rate: -0.005, dividendYield: -0.01);
        Assert.Equal(-0.005, market.Rate);
        Assert.Equal(-0.01, market.DividendYield);
    }

    [Fact]
    public void With_methods_change_one_value_and_keep_the_rest()
    {
        var market = Make.Market(100, 0.05, 0.01, 0.2);

        Assert.Equal(Make.Market(110, 0.05, 0.01, 0.2), market.WithSpot(110));
        Assert.Equal(Make.Market(100, 0.06, 0.01, 0.2), market.WithRate(0.06));
        Assert.Equal(Make.Market(100, 0.05, 0.01, 0.3), market.WithVolatility(0.3));
        Assert.Equal(Make.Today.AddDays(1), market.WithValuationDate(Make.Today.AddDays(1)).ValuationDate);
    }

    [Fact]
    public void With_methods_still_validate() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Make.Market(100).WithVolatility(-0.1));
}

public class ResultTypeTests
{
    private static readonly Greeks SampleGreeks = new(0.78, 0.05, 0.09, -0.012, 0.15, GreekMethod.Analytical);
    private static readonly PricingDiagnostics NoDiagnostics = new(null, TimeSpan.Zero);

    [Fact]
    public void Greeks_accept_negative_values() =>
        Assert.Equal(-0.4, new Greeks(-0.4, 0.05, 0.1, -0.02, -0.1, GreekMethod.Tree).Delta);

    [Fact]
    public void Greeks_reject_nan() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Greeks(double.NaN, 0, 0, 0, 0, GreekMethod.Analytical));

    [Fact]
    public void Delta_only_greeks_have_zero_everything_else() =>
        Assert.Equal(new Greeks(1, 0, 0, 0, 0, GreekMethod.Tree), Greeks.DeltaOnly(1, GreekMethod.Tree));

    [Fact]
    public void Result_accepts_zero_price() =>
        Assert.Equal(0, new PricingResult(0, SampleGreeks, "BSM", NoDiagnostics).Price);

    [Theory]
    [InlineData(-0.01)]
    [InlineData(double.NaN)]
    public void Result_rejects_invalid_price(double price) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PricingResult(price, SampleGreeks, "BSM", NoDiagnostics));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Result_requires_model_name(string name) =>
        Assert.Throws<ArgumentException>(() => new PricingResult(1.0, SampleGreeks, name, NoDiagnostics));

    [Fact]
    public void Diagnostics_reject_non_positive_steps() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PricingDiagnostics(0, TimeSpan.Zero));

    [Fact]
    public void Diagnostics_copy_notes_so_callers_cannot_mutate_them()
    {
        var notes = new List<string> { "first" };
        var diagnostics = new PricingDiagnostics(100, TimeSpan.Zero, notes);
        notes.Add("added later");
        Assert.Single(diagnostics.Notes);
    }
}

public class Actual365FixedTests
{
    private readonly IDayCounter _dayCounter = new Actual365Fixed();

    [Theory]
    [InlineData(2027, 0, 0.0)]
    [InlineData(2027, 365, 1.0)]
    [InlineData(2028, 366, 366.0 / 365.0)]
    public void Divides_actual_days_by_365(int year, int days, double expected)
    {
        var start = new DateOnly(year, 1, 1);
        Assert.Equal(expected, _dayCounter.YearFraction(start, start.AddDays(days)), Tolerance.SameComputation);
    }

    [Fact]
    public void End_before_start_throws() =>
        Assert.Throws<ArgumentException>(() => _dayCounter.YearFraction(new DateOnly(2027, 6, 1), new DateOnly(2027, 1, 1)));
}
