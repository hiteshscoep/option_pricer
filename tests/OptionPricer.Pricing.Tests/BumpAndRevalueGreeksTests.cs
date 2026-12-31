using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class BumpAndRevalueGreeksTests
{
    private static readonly IDayCounter Calendar = new Actual365Fixed();
    private static readonly VanillaOption OneYearCall = Make.Option(105, daysToExpiry: 365);
    private static readonly MarketSnapshot Market = Make.Market(100, 0.04, 0.015, 0.30);

    [Fact]
    public void Matches_analytical_greeks_of_the_wrapped_engine()
    {
        var engine = new BlackScholesMertonEngine(Calendar);
        var exact = engine.Price(OneYearCall, Market);
        var bumped = new BumpAndRevalueGreeks(engine).Price(OneYearCall, Market);

        Assert.Equal(exact.Price, bumped.Price);
        Assert.Equal(exact.Greeks.Delta, bumped.Greeks.Delta, Tolerance.CentralDifference);
        Assert.Equal(exact.Greeks.Gamma, bumped.Greeks.Gamma, Tolerance.SecondDifference);
        Assert.Equal(exact.Greeks.Vega, bumped.Greeks.Vega, Tolerance.CentralDifference);
        Assert.Equal(exact.Greeks.Rho, bumped.Greeks.Rho, Tolerance.CentralDifference);
        Assert.Equal(exact.Greeks.Theta, bumped.Greeks.Theta, Tolerance.TreeSecondOrderGreek);
        Assert.Equal(GreekMethod.FiniteDifference, bumped.Greeks.Method);
    }

    [Fact]
    public void Delegates_identity_and_support_to_the_wrapped_engine()
    {
        var engine = new BlackScholesMertonEngine(Calendar);
        var decorated = new BumpAndRevalueGreeks(engine);

        Assert.Equal(engine.Model, decorated.Model);
        Assert.Equal(engine.Name, decorated.Name);
        Assert.False(decorated.Supports(Make.Option(100, style: ExerciseStyle.American)));
    }

    [Fact]
    public void Appends_a_note_to_the_wrapped_engine_notes()
    {
        var result = new BumpAndRevalueGreeks(new BlackScholesMertonEngine(Calendar)).Price(OneYearCall, Market);
        Assert.Contains(result.Diagnostics.Notes, note => note.Contains("bump-and-reprice"));
    }

    [Fact]
    public void Works_with_a_lattice_engine_for_american_options()
    {
        var put = Make.Option(100, OptionRight.Put, ExerciseStyle.American, 180);
        var greeks = new BumpAndRevalueGreeks(new BinomialEngine(Calendar, 300), BumpSizes.Lattice).Price(put, Make.Market(100)).Greeks;

        Assert.InRange(greeks.Delta, -1, 0);
        Assert.True(greeks.Gamma > 0);
        Assert.True(greeks.Vega > 0);
    }

    [Fact]
    public void Theta_is_zero_on_expiry_day() =>
        Assert.Equal(0, new BumpAndRevalueGreeks(new BlackScholesMertonEngine(Calendar)).Price(Make.Option(100, daysToExpiry: 0), Market).Greeks.Theta);
}
