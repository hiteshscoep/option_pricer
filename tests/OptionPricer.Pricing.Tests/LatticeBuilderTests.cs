using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

public class LatticeBuilderTests
{
    private const double FiveMonths = 5.0 / 12;
    private static readonly MarketSnapshot Market = Make.Market(50, 0.10, 0, 0.40);

    private static VanillaOption Put(ExerciseStyle style) => Make.Option(50, OptionRight.Put, style);

    private static BinomialTree Build(ExerciseStyle style, int steps) =>
        new LatticeBuilder(new FixedYearFraction(FiveMonths)).Build(Put(style), Market, steps);

    [Theory]
    [InlineData(ExerciseStyle.European, 2)]
    [InlineData(ExerciseStyle.American, 5)]
    [InlineData(ExerciseStyle.American, LatticeBuilder.MaxSteps)]
    public void Root_equals_engine_price(ExerciseStyle style, int steps) =>
        Assert.Equal(Make.Binomial(FiveMonths, steps).Price(Put(style), Market).Price, Build(style, steps).RootValue, Tolerance.SameComputation);

    [Fact]
    public void Tree_remembers_the_option_it_priced() =>
        Assert.Equal(Put(ExerciseStyle.American), Build(ExerciseStyle.American, 3).Option);

    [Fact]
    public void Each_level_has_one_more_node_than_the_last()
    {
        var tree = Build(ExerciseStyle.American, 5);
        Assert.Equal(6, tree.Levels.Count);
        Assert.All(Enumerable.Range(0, 6), step => Assert.Equal(step + 1, tree.Levels[step].Count));
    }

    [Fact]
    public void Terminal_nodes_hold_the_payoff() =>
        Assert.All(Build(ExerciseStyle.European, 5).Levels[5], node => Assert.Equal(Math.Max(50 - node.Spot, 0), node.Value, Tolerance.SameComputation));

    [Fact]
    public void Only_american_trees_exercise_early()
    {
        Assert.Contains(Build(ExerciseStyle.American, 5).Nodes, node => node.ExercisedEarly);
        Assert.DoesNotContain(Build(ExerciseStyle.European, 5).Nodes, node => node.ExercisedEarly);
    }

    [Fact]
    public void Exercised_nodes_are_worth_their_intrinsic_value() =>
        Assert.All(Build(ExerciseStyle.American, 10).Nodes.Where(node => node.ExercisedEarly), node =>
        {
            Assert.Equal(node.Intrinsic, node.Value);
            Assert.True(node.Intrinsic > node.Continuation);
        });

    [Theory]
    [InlineData(0)]
    [InlineData(LatticeBuilder.MaxSteps + 1)]
    public void Rejects_steps_outside_visual_range(int steps) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Build(ExerciseStyle.American, steps));
}
