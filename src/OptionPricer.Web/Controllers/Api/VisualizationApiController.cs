using Microsoft.AspNetCore.Mvc;
using OptionPricer.Pricing;
using OptionPricer.Web.Infrastructure;
using OptionPricer.Web.Models;
using OptionPricer.Web.Models.Results;

namespace OptionPricer.Web.Controllers.Api;

[ApiController]
[Route("api/visual")]
[Produces("application/json")]
[DomainExceptionFilter]
public sealed class VisualizationApiController(IPricingService pricing, TimeProvider clock) : ControllerBase
{
    [HttpPost("tree")]
    public TreeDiagram Tree(OptionInput input) =>
        TreeDiagram.From(pricing.Tree(input.ToRequest(clock.Today())));
}
