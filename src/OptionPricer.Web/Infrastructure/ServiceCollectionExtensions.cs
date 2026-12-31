using OptionPricer.Domain;
using OptionPricer.Pricing;

namespace OptionPricer.Web.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOptionPricing(this IServiceCollection services) => services
        .AddSingleton<IDayCounter, Actual365Fixed>()
        .AddSingleton<IPricingEngineFactory, PricingEngineFactory>()
        .AddSingleton<ILatticeBuilder, LatticeBuilder>()
        .AddSingleton<IImpliedVolatilitySolver, ImpliedVolatilitySolver>()
        .AddSingleton<IConvergenceAnalyzer, ConvergenceAnalyzer>()
        .AddSingleton<IPricingService, PricingService>();
}
