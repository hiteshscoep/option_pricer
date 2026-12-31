using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public interface IPricingEngineFactory
{
    IPricingEngine Create(PricingModel model, int steps = BinomialEngine.DefaultSteps);

    IEnumerable<IPricingEngine> CreateAll(int steps = BinomialEngine.DefaultSteps);

    PricingModel PreferredModel(VanillaOption option);
}

public sealed class PricingEngineFactory(IDayCounter dayCounter) : IPricingEngineFactory
{
    private readonly IDayCounter _dayCounter = dayCounter ?? throw new ArgumentNullException(nameof(dayCounter));

    public IPricingEngine Create(PricingModel model, int steps = BinomialEngine.DefaultSteps) => model switch
    {
        PricingModel.BlackScholesMerton => new BlackScholesMertonEngine(_dayCounter),
        PricingModel.Binomial => new BinomialEngine(_dayCounter, steps),
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, "Unknown pricing model."),
    };

    public IEnumerable<IPricingEngine> CreateAll(int steps = BinomialEngine.DefaultSteps) =>
        Enum.GetValues<PricingModel>().Select(model => Create(model, steps));

    public PricingModel PreferredModel(VanillaOption option) =>
        option.IsAmerican ? PricingModel.Binomial : PricingModel.BlackScholesMerton;
}
