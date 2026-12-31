using Microsoft.AspNetCore.Mvc;
using OptionPricer.Pricing;
using OptionPricer.Web.Infrastructure;
using OptionPricer.Web.Models;
using OptionPricer.Web.Models.Results;

namespace OptionPricer.Web.Controllers;

public sealed class PricingController(IPricingService pricing, TimeProvider clock) : Controller
{
    [HttpGet]
    public IActionResult Index(OptionInput input)
    {
        ModelState.Clear();
        return View(input);
    }

    [HttpGet]
    public IActionResult Results(OptionInput input)
    {
        if (!ModelState.IsValid)
            return View(nameof(Index), input);

        try
        {
            return View(new ResultsViewModel(input, pricing.Summarize(input.ToRequest(clock.Today()))));
        }
        catch (Exception exception) when (DomainErrors.IsUserFacing(exception))
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(nameof(Index), input);
        }
    }

    [Route("Pricing/Error")]
    public IActionResult Error() => View();
}
