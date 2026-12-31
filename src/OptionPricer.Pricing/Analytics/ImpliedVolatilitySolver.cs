using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public enum ImpliedVolatilityMethod { NewtonRaphson, Brent }

public sealed record ImpliedVolatilityResult(
    bool Succeeded,
    double? Volatility,
    int Iterations,
    ImpliedVolatilityMethod? Method,
    string? FailureReason)
{
    public static ImpliedVolatilityResult Success(double volatility, int iterations, ImpliedVolatilityMethod method) =>
        new(true, volatility, iterations, method, null);

    public static ImpliedVolatilityResult Failure(string reason) => new(false, null, 0, null, reason);
}

public interface IImpliedVolatilitySolver
{
    ImpliedVolatilityResult Solve(IPricingEngine engine, VanillaOption option, MarketSnapshot market, double targetPrice);
}

public sealed class ImpliedVolatilitySolver(IDayCounter dayCounter) : IImpliedVolatilitySolver
{
    public const double MinVolatility = 1e-4;
    public const double MaxVolatility = 5.0;

    private const int MaxIterations = 100;
    private const double VolatilityTolerance = 1e-12;
    private const double MinVegaPerUnit = 1e-8;
    private const double MachineEpsilon = 2.220446049250313e-16;

    private readonly IDayCounter _dayCounter = dayCounter ?? throw new ArgumentNullException(nameof(dayCounter));

    public ImpliedVolatilityResult Solve(IPricingEngine engine, VanillaOption option, MarketSnapshot market, double targetPrice)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(option);
        ArgumentNullException.ThrowIfNull(market);

        if (!double.IsFinite(targetPrice) || targetPrice <= 0)
            return ImpliedVolatilityResult.Failure("The market price must be a positive number.");

        double years = _dayCounter.YearFraction(market.ValuationDate, option.Expiry);
        if (years == 0)
            return ImpliedVolatilityResult.Failure("Implied volatility is undefined for an option that expires today.");

        double PriceAt(double volatility) => engine.Price(option, market.WithVolatility(volatility)).Price;
        double priceTolerance = 1e-12 * Math.Max(1.0, targetPrice);
        double floor = LowestPriceableVolatility(PriceAt);

        if (targetPrice < PriceAt(floor) - priceTolerance)
            return ImpliedVolatilityResult.Failure("The price is below the option's no-arbitrage minimum, so no volatility can produce it.");
        if (targetPrice > PriceAt(MaxVolatility) + priceTolerance)
            return ImpliedVolatilityResult.Failure($"The price is above the option's value at {MaxVolatility:P0} volatility.");

        var guess = Math.Clamp(InitialGuess(targetPrice, market.Spot, years), Math.Max(2 * floor, 0.01), MaxVolatility / 2);
        return Newton(engine, option, market, targetPrice, guess, floor, priceTolerance)
               ?? Brent(v => PriceAt(v) - targetPrice, floor, MaxVolatility);
    }

    private static double LowestPriceableVolatility(Func<double, double> priceAt)
    {
        for (double volatility = MinVolatility; volatility < MaxVolatility; volatility *= 2)
        {
            try
            {
                priceAt(volatility);
                return volatility;
            }
            catch (PricingException)
            {
            }
        }
        return MaxVolatility;
    }

    private static double InitialGuess(double price, double spot, double years) =>
        Math.Sqrt(2 * Math.PI / years) * price / spot;

    private static ImpliedVolatilityResult? Newton(
        IPricingEngine engine, VanillaOption option, MarketSnapshot market, double target, double guess, double floor, double priceTolerance)
    {
        double volatility = guess;
        for (int i = 1; i <= MaxIterations / 2; i++)
        {
            var result = engine.Price(option, market.WithVolatility(volatility));
            double error = result.Price - target;
            if (Math.Abs(error) <= priceTolerance)
                return ImpliedVolatilityResult.Success(volatility, i, ImpliedVolatilityMethod.NewtonRaphson);

            double vegaPerUnit = result.Greeks.Vega / Conventions.OnePercent;
            if (vegaPerUnit < MinVegaPerUnit)
                return null;

            double next = volatility - error / vegaPerUnit;
            if (!double.IsFinite(next) || next <= floor || next >= MaxVolatility)
                return null;
            if (Math.Abs(next - volatility) < VolatilityTolerance)
                return ImpliedVolatilityResult.Success(next, i, ImpliedVolatilityMethod.NewtonRaphson);

            volatility = next;
        }
        return null;
    }

    private static ImpliedVolatilityResult Brent(Func<double, double> f, double low, double high)
    {
        double a = low, b = high, fa = f(a), fb = f(b);
        if (fa == 0) return ImpliedVolatilityResult.Success(a, 0, ImpliedVolatilityMethod.Brent);
        if (fb == 0) return ImpliedVolatilityResult.Success(b, 0, ImpliedVolatilityMethod.Brent);

        double c = a, fc = fa, d = b - a, e = d;
        for (int i = 1; i <= MaxIterations; i++)
        {
            if (Math.Sign(fb) == Math.Sign(fc))
            {
                (c, fc) = (a, fa);
                d = e = b - a;
            }
            if (Math.Abs(fc) < Math.Abs(fb))
            {
                (a, fa) = (b, fb);
                (b, fb) = (c, fc);
                (c, fc) = (a, fa);
            }

            double tolerance = 2 * MachineEpsilon * Math.Abs(b) + 0.5 * VolatilityTolerance;
            double midpoint = 0.5 * (c - b);
            if (Math.Abs(midpoint) <= tolerance || fb == 0)
                return ImpliedVolatilityResult.Success(b, i, ImpliedVolatilityMethod.Brent);

            if (Math.Abs(e) >= tolerance && Math.Abs(fa) > Math.Abs(fb))
            {
                double s = fb / fa, p, q;
                if (a == c)
                {
                    p = 2 * midpoint * s;
                    q = 1 - s;
                }
                else
                {
                    double qa = fa / fc, r = fb / fc;
                    p = s * (2 * midpoint * qa * (qa - r) - (b - a) * (r - 1));
                    q = (qa - 1) * (r - 1) * (s - 1);
                }
                if (p > 0) q = -q;
                p = Math.Abs(p);

                if (2 * p < Math.Min(3 * midpoint * q - Math.Abs(tolerance * q), Math.Abs(e * q)))
                {
                    e = d;
                    d = p / q;
                }
                else
                {
                    d = midpoint;
                    e = d;
                }
            }
            else
            {
                d = midpoint;
                e = d;
            }

            (a, fa) = (b, fb);
            b += Math.Abs(d) > tolerance ? d : Math.CopySign(tolerance, midpoint);
            fb = f(b);
        }
        return ImpliedVolatilityResult.Failure("The solver did not converge.");
    }
}
