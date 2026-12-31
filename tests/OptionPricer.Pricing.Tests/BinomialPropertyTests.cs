using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class BinomialPropertyTests
{
    public static IEnumerable<object[]> Scenarios => Scenario.Random(100, seed: 7);

    private static double Tree(Scenario x, OptionRight right, ExerciseStyle style) =>
        x.Result(Make.Binomial(x.Years, 200), right, style).Price;

    [Theory, MemberData(nameof(Scenarios))]
    public void American_is_worth_at_least_european(Scenario x)
    {
        foreach (var right in Enum.GetValues<OptionRight>())
            Assert.True(
                Tree(x, right, ExerciseStyle.American) >= Tree(x, right, ExerciseStyle.European) - Tolerance.SameComputation * x.Spot,
                $"{right}: {x}");
    }

    [Theory, MemberData(nameof(Scenarios))]
    public void American_is_worth_at_least_intrinsic(Scenario x)
    {
        Assert.True(Tree(x, OptionRight.Call, ExerciseStyle.American) >= Math.Max(x.Spot - x.Strike, 0), $"call: {x}");
        Assert.True(Tree(x, OptionRight.Put, ExerciseStyle.American) >= Math.Max(x.Strike - x.Spot, 0), $"put: {x}");
    }
}
