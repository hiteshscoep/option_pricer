using System.ComponentModel.DataAnnotations;
using System.Globalization;
using OptionPricer.Domain;
using OptionPricer.Pricing;

namespace OptionPricer.Web.Models;

public abstract class ContractInput
{
    [Display(Name = "Spot price")]
    [Range(0.01, 1_000_000)]
    public double Spot { get; set; } = 42;

    [Display(Name = "Strike price")]
    [Range(0.01, 1_000_000)]
    public double Strike { get; set; } = 40;

    [Display(Name = "Days to expiry")]
    [Range(0, 3650)]
    public int DaysToExpiry { get; set; } = 182;

    [Display(Name = "Risk-free rate (%)")]
    [Range(-10.0, 50.0)]
    public double RatePercent { get; set; } = 10;

    [Display(Name = "Dividend yield (%)")]
    [Range(-10.0, 50.0)]
    public double DividendYieldPercent { get; set; }

    [Display(Name = "Call or put")]
    public OptionRight Right { get; set; } = OptionRight.Call;

    [Display(Name = "Exercise style")]
    public ExerciseStyle Style { get; set; } = ExerciseStyle.European;

    [Display(Name = "Model")]
    public PricingModel Model { get; set; } = PricingModel.BlackScholesMerton;

    [Display(Name = "Binomial steps")]
    [Range(BinomialEngine.MinSteps, BinomialEngine.MaxSteps)]
    public int Steps { get; set; } = BinomialEngine.DefaultSteps;

    public virtual Dictionary<string, string> ToRouteValues() => new()
    {
        [nameof(Spot)] = Format(Spot),
        [nameof(Strike)] = Format(Strike),
        [nameof(DaysToExpiry)] = DaysToExpiry.ToString(CultureInfo.InvariantCulture),
        [nameof(RatePercent)] = Format(RatePercent),
        [nameof(DividendYieldPercent)] = Format(DividendYieldPercent),
        [nameof(Right)] = Right.ToString(),
        [nameof(Style)] = Style.ToString(),
        [nameof(Steps)] = Steps.ToString(CultureInfo.InvariantCulture),
    };

    protected static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);

    protected PricingRequest ToRequest(DateOnly today, double volatility) => new(
        new VanillaOption(Strike, today.AddDays(DaysToExpiry), Right, Style),
        new MarketSnapshot(today, Spot, RatePercent / 100, DividendYieldPercent / 100, volatility),
        Model,
        Steps);
}

public class OptionInput : ContractInput
{
    [Display(Name = "Volatility (%)")]
    [Range(0.1, 500.0)]
    public double VolatilityPercent { get; set; } = 20;

    public PricingRequest ToRequest(DateOnly today) => ToRequest(today, VolatilityPercent / 100);

    public override Dictionary<string, string> ToRouteValues()
    {
        var values = base.ToRouteValues();
        values[nameof(VolatilityPercent)] = Format(VolatilityPercent);
        return values;
    }
}

public sealed class ImpliedVolatilityInput : ContractInput
{
    private const double PlaceholderVolatility = 0.2;

    [Display(Name = "Market price")]
    [Range(0.0001, 1_000_000)]
    public double MarketPrice { get; set; } = 4.76;

    public PricingRequest ToRequest(DateOnly today) => ToRequest(today, PlaceholderVolatility);
}
