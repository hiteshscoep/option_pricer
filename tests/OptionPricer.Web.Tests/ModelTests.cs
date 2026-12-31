using OptionPricer.Domain;
using OptionPricer.Pricing;
using OptionPricer.Web.Models;
using OptionPricer.Web.Models.Results;

namespace OptionPricer.Web.Tests;

public class InputModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Fact]
    public void Option_input_converts_percentages_and_days()
    {
        var input = new OptionInput { Spot = 100, Strike = 95, DaysToExpiry = 30, RatePercent = 5, DividendYieldPercent = 1, VolatilityPercent = 25, Right = OptionRight.Put, Model = PricingModel.Binomial, Steps = 300 };
        var request = input.ToRequest(Today);

        Assert.Equal(new VanillaOption(95, Today.AddDays(30), OptionRight.Put, ExerciseStyle.European), request.Option);
        Assert.Equal(new MarketSnapshot(Today, 100, 0.05, 0.01, 0.25), request.Market);
        Assert.Equal((PricingModel.Binomial, 300), (request.Model, request.Steps));
    }

    [Fact]
    public void Route_values_carry_every_parameter_back_to_the_form()
    {
        var values = new OptionInput { Spot = 55.5, VolatilityPercent = 30, Style = ExerciseStyle.American, Steps = 250 }.ToRouteValues();

        Assert.Equal("55.5", values["Spot"]);
        Assert.Equal("30", values["VolatilityPercent"]);
        Assert.Equal("American", values["Style"]);
        Assert.Equal("250", values["Steps"]);
        Assert.Equal(9, values.Count);
    }

    [Fact]
    public void Implied_volatility_input_uses_a_valid_placeholder_volatility() =>
        Assert.True(new ImpliedVolatilityInput().ToRequest(Today).Market.Volatility > 0);
}

public class ResultsViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static ResultsViewModel For(OptionInput input) =>
        new(input, Support.Service().Summarize(input.ToRequest(Today)));

    [Fact]
    public void European_results_include_a_chart_and_explain_the_formula()
    {
        var model = For(new OptionInput { Steps = 100 });

        Assert.NotNull(model.Chart);
        Assert.Contains("original Black-Scholes", model.FormulaExplanation);
        Assert.Equal(BlackScholesMertonEngine.NoDividendName, model.Summary.Formula!.ModelName);
    }

    [Fact]
    public void Dividend_paying_stock_uses_the_merton_name()
    {
        var model = For(new OptionInput { DividendYieldPercent = 2, Steps = 100 });

        Assert.Equal(BlackScholesMertonEngine.ModelName, model.Summary.Formula!.ModelName);
        Assert.Contains("Merton", model.FormulaExplanation);
    }

    [Fact]
    public void American_results_have_no_formula_or_chart()
    {
        var model = For(new OptionInput { Style = ExerciseStyle.American, Steps = 100 });

        Assert.Null(model.Chart);
        Assert.Null(model.FormulaExplanation);
    }

    [Fact]
    public void Input_json_round_trips_the_parameters_for_the_tree_script()
    {
        var values = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(For(new OptionInput { Spot = 61, Steps = 100 }).InputJson)!;
        Assert.Equal("61", values["Spot"]);
        Assert.Equal(9, values.Count);
    }

    [Fact]
    public void Description_summarizes_the_parameters() =>
        Assert.Equal(
            "European call · spot 42 · strike 40 · 182 days · volatility 20% · rate 10% · dividend yield 0%",
            For(new OptionInput { Steps = 100 }).Description);
}

public class TreeDiagramTests
{
    private static readonly BinomialTree Tree = new LatticeBuilder(new Actual365Fixed()).Build(
        new VanillaOption(50, new DateOnly(2027, 5, 28), OptionRight.Put, ExerciseStyle.American),
        new MarketSnapshot(new DateOnly(2026, 12, 28), 50, 0.10, 0, 0.40),
        5);

    [Fact]
    public void Has_a_node_per_lattice_node_and_two_arrows_per_parent()
    {
        var diagram = TreeDiagram.From(Tree);

        Assert.Equal(21, diagram.Nodes.Count);
        Assert.Equal(30, diagram.Edges.Count);
        Assert.True(diagram.IsAmerican);
        Assert.Equal(Tree.RootValue, diagram.RootValue);
        Assert.Contains(diagram.Nodes, node => node.ExercisedEarly);
        Assert.All(diagram.Nodes, node => Assert.InRange(node.Y + diagram.NodeHeight, 0, diagram.Height));
    }

    [Fact]
    public void Arrows_connect_each_parent_to_its_up_and_down_child()
    {
        var edges = TreeDiagram.From(Tree).Edges.Where(edge => edge.Step == 0).ToArray();

        Assert.Equal(new[] { (1, true), (0, false) }, edges.Select(edge => (edge.ToUpMoves, edge.IsUp)));
        Assert.All(edges, edge => Assert.True(edge.X2 > edge.X1));
    }

    [Fact]
    public void Up_children_are_drawn_above_down_children()
    {
        var level = TreeDiagram.From(Tree).Nodes.Where(node => node.Step == 1).OrderBy(node => node.UpMoves).ToArray();
        Assert.True(level[1].Y < level[0].Y);
    }
}

public class ConvergenceChartTests
{
    [Fact]
    public void Every_point_stays_inside_the_plot_area()
    {
        var series = new ConvergenceSeries([new(10, 4.70), new(20, 4.78), new(30, 4.74)], 4.75);
        var chart = ConvergenceChart.From(series);

        Assert.Equal(3, chart.Points.Count);
        Assert.Equal(4.74, chart.FinalPrice);
        Assert.NotNull(chart.ReferenceY);
        Assert.All(chart.Points, point =>
        {
            Assert.InRange(point.X, chart.Padding, chart.Width - chart.Padding);
            Assert.InRange(point.Y, chart.Padding, chart.Height - chart.Padding);
        });
    }

    [Fact]
    public void Higher_prices_are_drawn_higher_up()
    {
        var chart = ConvergenceChart.From(new ConvergenceSeries([new(10, 1.0), new(20, 2.0)], null));
        Assert.True(chart.Points[1].Y < chart.Points[0].Y);
    }
}

internal static class Support
{
    public static IPricingService Service()
    {
        var dayCounter = new Actual365Fixed();
        var engines = new PricingEngineFactory(dayCounter);
        return new PricingService(engines, new LatticeBuilder(dayCounter), new ImpliedVolatilitySolver(dayCounter), new ConvergenceAnalyzer(engines));
    }
}
