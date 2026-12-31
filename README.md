# option_pricer

Option pricing and risk analytics engine in C# / .NET 10 with a two-page ASP.NET Core MVC app and REST API.

Prices European and American vanilla options with Black-Scholes / Black-Scholes-Merton (closed form) and a Cox-Ross-Rubinstein binomial tree, and charts the tree's convergence to the formula. The engine and API also provide Greeks, implied volatility and full tree data.

## Run it

```bash
dotnet build
dotnet test
dotnet run --project src/OptionPricer.Web
```

Open http://localhost:5080. The OpenAPI spec is at `/openapi/v1.json`.

## Pages

1. **Parameters**: the option and market inputs.
2. **Results**: for European options, the Black-Scholes price (Black-Scholes-Merton when the stock pays a dividend yield), the binomial tree price, and a chart of the tree converging to the formula. For American options, the binomial tree price, since the formula cannot value early exercise.

   Both option types get an **animated binomial tree** with a steps slider (2–15): the tree grows one arrow at a time, then option values roll back from expiry to today, and early-exercise nodes light up for American options. Node positions are computed and tested in C#; the browser script only animates.

## Architecture (MVC)

| Layer | Project | Responsibility |
|---|---|---|
| Model | `OptionPricer.Domain` | Immutable, self-validating domain types: `VanillaOption`, `MarketSnapshot`, `Greeks`, `PricingResult`, day counting |
| Model | `OptionPricer.Pricing` | All pricing math: engines, lattice, implied volatility, convergence, application service |
| Controller | `OptionPricer.Web/Controllers` | Input/output only: bind, validate, map to domain, call `IPricingService` |
| View | `OptionPricer.Web/Views` and API JSON | Razor pages (parameters form; results with animated SVG tree and convergence chart); JSON responses for the API |

Dependencies point inward: Web → Pricing → Domain. The domain has no dependencies.

### Design patterns

- **Strategy**: `IPricingEngine`, implemented by `BlackScholesMertonEngine` and `BinomialEngine`.
- **Template Method**: `PricingEngineBase` owns validation, timing, expiry handling and result assembly; engines only implement `Value`.
- **Decorator**: `BumpAndRevalueGreeks` adds finite-difference Greeks to any engine.
- **Factory**: `PricingEngineFactory` creates engines by `PricingModel`.
- **Facade**: `PricingService` is the single entry point used by both controllers.
- **Shared kernel**: `LatticeParameters` and `LatticeKernel` are used by both the O(N)-memory pricing engine and `LatticeBuilder`, so the full tree data always equals the engine price.

## API

All endpoints take JSON with percentages as whole numbers (`"volatilityPercent": 20`) and omitted fields fall back to defaults.

| Endpoint | Returns |
|---|---|
| `POST /api/price` | Price, Greeks and diagnostics for the chosen model |
| `POST /api/summary` | Tree price, formula price (European only) and convergence series |
| `POST /api/implied-volatility` | Implied volatility from `marketPrice` (422 if no volatility fits) |
| `POST /api/tree` | Every node of a tree with up to 15 steps |
| `POST /api/convergence` | Binomial price versus steps, with the analytical reference |
| `POST /api/visual/tree` | Tree layout (node positions, arrows, labels) used by the animation |

Invalid input returns `400 ValidationProblemDetails`; unsupported combinations (for example Black-Scholes-Merton for an American option) return `400 ProblemDetails`.

## Testing

- **External references**: Hull's textbook examples (European and the five-month American put at 5 to 500 steps) and prices computed independently with SciPy.
- **No-arbitrage properties** across hundreds of reproducible random scenarios: put-call parity, price bounds, monotonicity, strike convexity, Greek signs, American ≥ European ≥ intrinsic.
- **Numerical checks**: analytical vs finite-difference Greeks, tree vs analytical Greeks, binomial convergence to Black-Scholes-Merton, implied-volatility round trips, Brent fallback when vega is unavailable.
- **Integration tests** with `WebApplicationFactory` for every API endpoint and both pages.

Tolerances are named constants (`Tolerance.ReferenceImplementation`, `Tolerance.TextbookRounding`, ...) so each comparison states why it is as strict as it is.

## Conventions

Rates, yields and volatility are continuously compounded annual decimals in the domain. Time uses ACT/365 Fixed. Vega is per volatility point, rho per 1% rate, theta per calendar day. All pricing math uses `double`.
