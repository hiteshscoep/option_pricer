using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class BlackScholesMertonPropertyTests
{
    public static IEnumerable<object[]> Scenarios => Scenario.Random(300, seed: 20261228);

    [Theory, MemberData(nameof(Scenarios))]
    public void Put_call_parity_holds(Scenario x) =>
        Assert.Equal(x.DiscountedSpot - x.DiscountedStrike, x.Bsm(OptionRight.Call) - x.Bsm(OptionRight.Put), Tolerance.NoArbitrage(x));

    [Theory, MemberData(nameof(Scenarios))]
    public void Prices_respect_no_arbitrage_bounds(Scenario x)
    {
        double tol = Tolerance.NoArbitrage(x);
        Assert.InRange(x.Bsm(OptionRight.Call), Math.Max(x.DiscountedSpot - x.DiscountedStrike, 0) - tol, x.DiscountedSpot + tol);
        Assert.InRange(x.Bsm(OptionRight.Put), Math.Max(x.DiscountedStrike - x.DiscountedSpot, 0) - tol, x.DiscountedStrike + tol);
    }

    [Theory, MemberData(nameof(Scenarios))]
    public void Prices_move_in_the_right_direction(Scenario x)
    {
        double tol = Tolerance.NoArbitrage(x);
        var bumps = new (Scenario Bumped, int CallDirection, int PutDirection, string Input)[]
        {
            (x with { Spot = x.Spot * 1.01 }, +1, -1, "spot"),
            (x with { Strike = x.Strike * 1.01 }, -1, +1, "strike"),
            (x with { Volatility = x.Volatility + 0.01 }, +1, +1, "volatility"),
        };

        foreach (var (bumped, callDirection, putDirection, input) in bumps)
        {
            Assert.True(callDirection * (bumped.Bsm(OptionRight.Call) - x.Bsm(OptionRight.Call)) >= -tol, $"call vs {input}: {x}");
            Assert.True(putDirection * (bumped.Bsm(OptionRight.Put) - x.Bsm(OptionRight.Put)) >= -tol, $"put vs {input}: {x}");
        }
    }

    [Theory, MemberData(nameof(Scenarios))]
    public void Call_price_is_convex_in_strike(Scenario x)
    {
        double h = 0.05 * x.Strike;
        double butterfly = (x with { Strike = x.Strike - h }).Bsm(OptionRight.Call)
                           - 2 * x.Bsm(OptionRight.Call)
                           + (x with { Strike = x.Strike + h }).Bsm(OptionRight.Call);
        Assert.True(butterfly >= -Tolerance.NoArbitrage(x), $"butterfly {butterfly} for {x}");
    }

    [Theory, MemberData(nameof(Scenarios))]
    public void Greeks_have_valid_signs_and_ranges(Scenario x)
    {
        var call = x.Result(Make.Bsm(x.Years), OptionRight.Call).Greeks;
        var put = x.Result(Make.Bsm(x.Years), OptionRight.Put).Greeks;
        double maxDelta = Math.Exp(-x.DividendYield * x.Years);

        Assert.InRange(call.Delta, 0, maxDelta);
        Assert.InRange(put.Delta, -maxDelta, 0);
        Assert.True(call.Gamma >= 0 && call.Vega >= 0, $"negative gamma or vega: {x}");
        Assert.Equal(call.Gamma, put.Gamma, Tolerance.SameComputation);
        Assert.Equal(call.Vega, put.Vega, Tolerance.SameComputation);
        Assert.Equal(maxDelta, call.Delta - put.Delta, Tolerance.SameComputation);
    }
}
