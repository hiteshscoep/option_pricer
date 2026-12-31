using Microsoft.AspNetCore.Mvc;
using OptionPricer.Pricing;
using OptionPricer.Web.Infrastructure;
using OptionPricer.Web.Models;
using OptionPricer.Web.Models.Api;

namespace OptionPricer.Web.Controllers.Api;

[ApiController]
[Route("api")]
[Produces("application/json")]
[DomainExceptionFilter]
public sealed class PricingApiController(IPricingService pricing, TimeProvider clock) : ControllerBase
{
    [HttpPost("price")]
    public PricingResponse Price(OptionInput input) =>
        PricingResponse.From(pricing.Price(input.ToRequest(clock.Today())));

    [HttpPost("summary")]
    public SummaryResponse Summary(OptionInput input) =>
        SummaryResponse.From(pricing.Summarize(input.ToRequest(clock.Today())));

    [HttpPost("implied-volatility")]
    public ActionResult<ImpliedVolatilityResult> ImpliedVolatility(ImpliedVolatilityInput input)
    {
        var result = pricing.ImpliedVolatility(input.ToRequest(clock.Today()), input.MarketPrice);
        return result.Succeeded
            ? result
            : Problem(title: "Implied volatility could not be found.", detail: result.FailureReason, statusCode: StatusCodes.Status422UnprocessableEntity);
    }

    [HttpPost("tree")]
    public TreeResponse Tree(OptionInput input) =>
        TreeResponse.From(pricing.Tree(input.ToRequest(clock.Today())));

    [HttpPost("convergence")]
    public ConvergenceSeries Convergence(OptionInput input) =>
        pricing.Convergence(input.ToRequest(clock.Today()));
}
