using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed record LatticeParameters
{
    public int Steps { get; }
    public double Spot { get; }
    public double TimeStep { get; }
    public double Up { get; }
    public double Down { get; }
    public double UpProbability { get; }
    public double DiscountPerStep { get; }

    private LatticeParameters(int steps, double spot, double timeStep, double up, double probability, double discount)
    {
        Steps = steps;
        Spot = spot;
        TimeStep = timeStep;
        Up = up;
        Down = 1.0 / up;
        UpProbability = probability;
        DiscountPerStep = discount;
    }

    public static LatticeParameters Create(MarketSnapshot market, double years, int steps)
    {
        ArgumentNullException.ThrowIfNull(market);
        if (steps < 1)
            throw new ArgumentOutOfRangeException(nameof(steps), steps, "A tree needs at least one step.");
        if (!(years > 0))
            throw new PricingException("The option expires today, so there is no time left to build a tree.");

        double dt = years / steps;
        double up = Math.Exp(market.Volatility * Math.Sqrt(dt));
        double down = 1.0 / up;
        double probability = (Math.Exp((market.Rate - market.DividendYield) * dt) - down) / (up - down);

        if (!(probability > 0 && probability < 1))
            throw new PricingException(
                $"The risk-neutral probability {probability:G4} is outside (0, 1): volatility is too low for {steps} steps. Increase the number of steps.");

        return new LatticeParameters(steps, market.Spot, dt, up, probability, Math.Exp(-market.Rate * dt));
    }

    public double SpotAt(int step, int upMoves) => Spot * Math.Pow(Up, 2 * upMoves - step);
}
