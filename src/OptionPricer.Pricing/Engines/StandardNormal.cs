using MathNet.Numerics.Distributions;

namespace OptionPricer.Pricing;

internal static class StandardNormal
{
    private static readonly double InverseSqrtTwoPi = 1.0 / Math.Sqrt(2.0 * Math.PI);

    public static double Cdf(double x) => Normal.CDF(0.0, 1.0, x);

    public static double Pdf(double x) => InverseSqrtTwoPi * Math.Exp(-0.5 * x * x);
}
