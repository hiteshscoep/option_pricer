using System.Diagnostics;
using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public readonly record struct Valuation(double Price, Greeks Greeks);

public abstract class PricingEngineBase(IDayCounter dayCounter) : IPricingEngine
{
    private readonly IDayCounter _dayCounter = dayCounter ?? throw new ArgumentNullException(nameof(dayCounter));

    public abstract PricingModel Model { get; }

    public abstract string Name { get; }

    protected abstract GreekMethod GreekMethod { get; }

    protected virtual int? DiagnosticSteps => null;

    public virtual bool Supports(VanillaOption option) => true;

    public PricingResult Price(VanillaOption option, MarketSnapshot market)
    {
        ArgumentNullException.ThrowIfNull(option);
        ArgumentNullException.ThrowIfNull(market);
        if (!Supports(option))
            throw new PricingException(UnsupportedMessage(option));

        long start = Stopwatch.GetTimestamp();
        double years = _dayCounter.YearFraction(market.ValuationDate, option.Expiry);
        var notes = new List<string>();

        var valuation = years == 0 ? AtExpiry(option, market, notes) : Value(option, market, years, notes);

        return new PricingResult(
            valuation.Price,
            valuation.Greeks,
            ResultName(market),
            new PricingDiagnostics(DiagnosticSteps, Stopwatch.GetElapsedTime(start), notes));
    }

    protected abstract Valuation Value(VanillaOption option, MarketSnapshot market, double years, ICollection<string> notes);

    protected virtual string ResultName(MarketSnapshot market) => Name;

    protected virtual string UnsupportedMessage(VanillaOption option) => $"{Name} cannot price {option.Style} options.";

    private Valuation AtExpiry(VanillaOption option, MarketSnapshot market, ICollection<string> notes)
    {
        notes.Add(Payoff.AtExpiryNote);
        return new Valuation(
            Payoff.Intrinsic(option, market.Spot),
            Greeks.DeltaOnly(Payoff.DeltaAtExpiry(option, market.Spot), GreekMethod));
    }
}
