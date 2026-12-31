using OptionPricer.Domain;

namespace OptionPricer.Web.Infrastructure;

public static class DomainErrors
{
    public static bool IsUserFacing(Exception exception) => exception is PricingException or ArgumentException;
}
