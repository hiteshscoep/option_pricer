namespace OptionPricer.Pricing;

public sealed record BumpSizes(double RelativeSpot, double Volatility, double Rate)
{
    public static readonly BumpSizes Smooth = new(1e-4, 1e-4, 1e-4);

    public static readonly BumpSizes Lattice = new(1e-2, 1e-2, 1e-3);

    public double VolatilityFor(double volatility) => Math.Min(Volatility, volatility / 2);
}

internal static class FiniteDifference
{
    public static double Central(Func<double, double> f, double x, double h) =>
        (f(x + h) - f(x - h)) / (2 * h);

    public static double Second(Func<double, double> f, double x, double h) =>
        (f(x + h) - 2 * f(x) + f(x - h)) / (h * h);
}
