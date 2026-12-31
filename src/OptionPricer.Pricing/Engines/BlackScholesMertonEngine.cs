using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed class BlackScholesMertonEngine(IDayCounter dayCounter) : PricingEngineBase(dayCounter)
{
    public const string ModelName = "Black-Scholes-Merton";
    public const string NoDividendName = "Black-Scholes";

    public override PricingModel Model => PricingModel.BlackScholesMerton;

    public override string Name => ModelName;

    protected override GreekMethod GreekMethod => GreekMethod.Analytical;

    public override bool Supports(VanillaOption option) => !option.IsAmerican;

    protected override string ResultName(MarketSnapshot market) =>
        market.DividendYield == 0 ? NoDividendName : ModelName;

    protected override string UnsupportedMessage(VanillaOption option) =>
        "Black-Scholes-Merton prices European options only. Use the binomial model for American options.";

    protected override Valuation Value(VanillaOption option, MarketSnapshot market, double years, ICollection<string> notes)
    {
        double s = market.Spot, k = option.Strike, r = market.Rate, q = market.DividendYield, sigma = market.Volatility;
        double sqrtT = Math.Sqrt(years);
        double sigmaSqrtT = sigma * sqrtT;
        double d1 = (Math.Log(s / k) + (r - q + 0.5 * sigma * sigma) * years) / sigmaSqrtT;
        double d2 = d1 - sigmaSqrtT;

        double dividendDiscount = Math.Exp(-q * years);
        double rateDiscount = Math.Exp(-r * years);
        double density = StandardNormal.Pdf(d1);

        double sign = option.IsCall ? 1.0 : -1.0;
        double nD1 = StandardNormal.Cdf(sign * d1);
        double nD2 = StandardNormal.Cdf(sign * d2);

        double price = sign * (s * dividendDiscount * nD1 - k * rateDiscount * nD2);
        double delta = sign * dividendDiscount * nD1;
        double gamma = dividendDiscount * density / (s * sigmaSqrtT);
        double vega = s * dividendDiscount * density * sqrtT;
        double theta = -s * dividendDiscount * density * sigma / (2.0 * sqrtT)
                       - sign * r * k * rateDiscount * nD2
                       + sign * q * s * dividendDiscount * nD1;
        double rho = sign * k * years * rateDiscount * nD2;

        var greeks = new Greeks(
            delta,
            gamma,
            vega * Conventions.OnePercent,
            theta / Conventions.DaysPerYear,
            rho * Conventions.OnePercent,
            GreekMethod.Analytical);

        return new Valuation(Math.Max(0.0, price), greeks);
    }
}
