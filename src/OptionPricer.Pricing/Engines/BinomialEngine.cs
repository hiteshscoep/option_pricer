using System.Buffers;
using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed class BinomialEngine : PricingEngineBase
{
    public const string ModelName = "Binomial (CRR)";
    public const int DefaultSteps = 500;
    public const int MinSteps = 2;
    public const int MaxSteps = 5000;

    public BinomialEngine(IDayCounter dayCounter, int steps = DefaultSteps) : base(dayCounter)
    {
        if (steps is < MinSteps or > MaxSteps)
            throw new ArgumentOutOfRangeException(nameof(steps), steps, $"The binomial model supports {MinSteps} to {MaxSteps} steps.");
        Steps = steps;
    }

    public int Steps { get; }

    public override PricingModel Model => PricingModel.Binomial;

    public override string Name => ModelName;

    protected override GreekMethod GreekMethod => GreekMethod.Tree;

    protected override int? DiagnosticSteps => Steps;

    protected override Valuation Value(VanillaOption option, MarketSnapshot market, double years, ICollection<string> notes)
    {
        if (option.IsAmerican && option.IsCall && market.DividendYield == 0 && market.Rate >= 0)
            notes.Add("With no dividends and a non-negative rate, early exercise of a call is never optimal, so this equals the European price.");
        notes.Add("Delta, gamma and theta are read from the tree; vega and rho use bump-and-reprice.");

        var tree = Rollback(option, LatticeParameters.Create(market, years, Steps));
        double PriceAt(MarketSnapshot bumped) => Rollback(option, LatticeParameters.Create(bumped, years, Steps)).Root;

        var bumps = BumpSizes.Lattice;
        double vega = FiniteDifference.Central(v => PriceAt(market.WithVolatility(v)), market.Volatility, bumps.VolatilityFor(market.Volatility));
        double rho = FiniteDifference.Central(r => PriceAt(market.WithRate(r)), market.Rate, bumps.Rate);

        var greeks = new Greeks(
            tree.Delta,
            tree.Gamma,
            vega * Conventions.OnePercent,
            tree.Theta / Conventions.DaysPerYear,
            rho * Conventions.OnePercent,
            GreekMethod.Tree);

        return new Valuation(tree.Root, greeks);
    }

    private readonly record struct RollbackResult(double Root, double Delta, double Gamma, double Theta);

    private static RollbackResult Rollback(VanillaOption option, LatticeParameters lattice)
    {
        int n = lattice.Steps;
        var kernel = new LatticeKernel(option, lattice);
        double[] values = ArrayPool<double>.Shared.Rent(n + 1);
        try
        {
            for (int j = 0; j <= n; j++)
                values[j] = kernel.Terminal(j);

            double f10 = 0, f11 = 0, f20 = 0, f21 = 0, f22 = 0;
            if (n == 2) (f20, f21, f22) = (values[0], values[1], values[2]);
            for (int step = n - 1; step >= 0; step--)
            {
                for (int j = 0; j <= step; j++)
                    values[j] = kernel.Evaluate(step, j, values[j + 1], values[j]).Value;

                if (step == 2) (f20, f21, f22) = (values[0], values[1], values[2]);
                if (step == 1) (f10, f11) = (values[0], values[1]);
            }

            double s = lattice.Spot, u = lattice.Up, d = lattice.Down;
            double delta = (f11 - f10) / (s * u - s * d);
            double upperDelta = (f22 - f21) / (s * u * u - s);
            double lowerDelta = (f21 - f20) / (s - s * d * d);
            double gamma = (upperDelta - lowerDelta) / (0.5 * (s * u * u - s * d * d));
            double theta = (f21 - values[0]) / (2 * lattice.TimeStep);

            return new RollbackResult(values[0], delta, gamma, theta);
        }
        finally
        {
            ArrayPool<double>.Shared.Return(values);
        }
    }
}
