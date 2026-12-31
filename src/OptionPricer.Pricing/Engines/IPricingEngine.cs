using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public interface IPricingEngine
{
    PricingModel Model { get; }

    string Name { get; }

    bool Supports(VanillaOption option);

    PricingResult Price(VanillaOption option, MarketSnapshot market);
}
