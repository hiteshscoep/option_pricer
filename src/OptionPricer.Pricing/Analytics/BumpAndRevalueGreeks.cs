using System.Diagnostics;
using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed class BumpAndRevalueGreeks(IPricingEngine inner, BumpSizes? bumps = null) : IPricingEngine
{
    private readonly IPricingEngine _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly BumpSizes _bumps = bumps ?? BumpSizes.Smooth;

    public PricingModel Model => _inner.Model;

    public string Name => _inner.Name;

    public bool Supports(VanillaOption option) => _inner.Supports(option);

    public PricingResult Price(VanillaOption option, MarketSnapshot market)
    {
        long start = Stopwatch.GetTimestamp();
        var baseline = _inner.Price(option, market);
        double PriceAt(MarketSnapshot bumped) => _inner.Price(option, bumped).Price;

        double spotStep = market.Spot * _bumps.RelativeSpot;
        double delta = FiniteDifference.Central(s => PriceAt(market.WithSpot(s)), market.Spot, spotStep);
        double gamma = FiniteDifference.Second(s => PriceAt(market.WithSpot(s)), market.Spot, spotStep);
        double vega = FiniteDifference.Central(v => PriceAt(market.WithVolatility(v)), market.Volatility, _bumps.VolatilityFor(market.Volatility));
        double rho = FiniteDifference.Central(r => PriceAt(market.WithRate(r)), market.Rate, _bumps.Rate);
        double theta = option.Expiry > market.ValuationDate
            ? PriceAt(market.WithValuationDate(market.ValuationDate.AddDays(1))) - baseline.Price
            : 0.0;

        var greeks = new Greeks(delta, gamma, vega * Conventions.OnePercent, theta, rho * Conventions.OnePercent, GreekMethod.FiniteDifference);
        var notes = baseline.Diagnostics.Notes.Append("Greeks computed by bump-and-reprice; theta is the change over one calendar day.");
        var diagnostics = new PricingDiagnostics(baseline.Diagnostics.Steps, Stopwatch.GetElapsedTime(start), notes);

        return new PricingResult(baseline.Price, greeks, Name, diagnostics);
    }
}
