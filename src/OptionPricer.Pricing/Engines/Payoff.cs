using OptionPricer.Domain;

namespace OptionPricer.Pricing;

internal static class Payoff
{
    public const string AtExpiryNote = "The option expires today: its price is its intrinsic value and only delta is non-zero.";

    public static double Intrinsic(VanillaOption option, double spot) =>
        option.IsCall ? Math.Max(spot - option.Strike, 0.0) : Math.Max(option.Strike - spot, 0.0);

    public static double DeltaAtExpiry(VanillaOption option, double spot)
    {
        double sign = option.IsCall ? 1.0 : -1.0;
        if (spot == option.Strike) return 0.5 * sign;
        bool inTheMoney = option.IsCall ? spot > option.Strike : spot < option.Strike;
        return inTheMoney ? sign : 0.0;
    }
}
