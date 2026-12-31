using OptionPricer.Domain;

namespace OptionPricer.Pricing.Tests;

internal sealed class FixedYearFraction(double years) : IDayCounter
{
    public string Name => $"Fixed({years})";

    public double YearFraction(DateOnly start, DateOnly end) => years;
}

internal static class Tolerance
{
    public const double TextbookRounding = 0.005;
    public const double ReferenceImplementation = 1e-9;
    public const double SameComputation = 1e-12;
    public const double CentralDifference = 1e-6;
    public const double SecondDifference = 1e-5;
    public const double TreeFirstOrderGreek = 1e-3;
    public const double TreeSecondOrderGreek = 1e-4;
    public const double ConvergedTree = 0.01;
    public const double RoundTripVolatility = 1e-8;

    public static double NoArbitrage(Scenario x) => 1e-10 * Math.Max(x.Spot, x.Strike);
}

internal static class Make
{
    public static readonly DateOnly Today = new(2026, 12, 28);

    public static VanillaOption Option(
        double strike,
        OptionRight right = OptionRight.Call,
        ExerciseStyle style = ExerciseStyle.European,
        int daysToExpiry = 1) =>
        new(strike, Today.AddDays(daysToExpiry), right, style);

    public static MarketSnapshot Market(double spot, double rate = 0.05, double dividendYield = 0, double volatility = 0.2) =>
        new(Today, spot, rate, dividendYield, volatility);

    public static IPricingEngine Bsm(double years) => new BlackScholesMertonEngine(new FixedYearFraction(years));

    public static IPricingEngine Binomial(double years, int steps = BinomialEngine.DefaultSteps) =>
        new BinomialEngine(new FixedYearFraction(years), steps);

    public static IPricingService Service()
    {
        var dayCounter = new Actual365Fixed();
        var engines = new PricingEngineFactory(dayCounter);
        return new PricingService(engines, new LatticeBuilder(dayCounter), new ImpliedVolatilitySolver(dayCounter), new ConvergenceAnalyzer(engines));
    }
}

internal static class Numerical
{
    public static double Central(Func<double, double> f, double x, double h) => (f(x + h) - f(x - h)) / (2 * h);

    public static double Second(Func<double, double> f, double x, double h) => (f(x + h) - 2 * f(x) + f(x - h)) / (h * h);
}

public sealed record Scenario(double Spot, double Strike, double Rate, double DividendYield, double Volatility, double Years)
{
    public VanillaOption Option(OptionRight right, ExerciseStyle style = ExerciseStyle.European) => Make.Option(Strike, right, style);

    public MarketSnapshot Market() => Make.Market(Spot, Rate, DividendYield, Volatility);

    public PricingResult Result(IPricingEngine engine, OptionRight right, ExerciseStyle style = ExerciseStyle.European) =>
        engine.Price(Option(right, style), Market());

    public double Bsm(OptionRight right) => Result(Make.Bsm(Years), right).Price;

    public double DiscountedSpot => Spot * Math.Exp(-DividendYield * Years);

    public double DiscountedStrike => Strike * Math.Exp(-Rate * Years);

    public override string ToString() =>
        $"S={Spot:G6} K={Strike:G6} r={Rate:G4} q={DividendYield:G4} vol={Volatility:G4} T={Years:G4}";

    public static IEnumerable<object[]> Random(int count, int seed)
    {
        var rng = new Random(seed);
        double Between(double low, double high) => low + (high - low) * rng.NextDouble();

        for (int i = 0; i < count; i++)
        {
            double spot = Between(10, 500);
            yield return
            [
                new Scenario(spot, spot * Between(0.5, 1.5), Between(-0.01, 0.10), Between(0, 0.06), Between(0.05, 0.80), Between(0.02, 3.0)),
            ];
        }
    }
}
