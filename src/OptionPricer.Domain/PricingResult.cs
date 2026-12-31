namespace OptionPricer.Domain;

public sealed record PricingDiagnostics
{
    public int? Steps { get; }
    public TimeSpan Elapsed { get; }
    public IReadOnlyList<string> Notes { get; }

    public PricingDiagnostics(int? steps, TimeSpan elapsed, IEnumerable<string>? notes = null)
    {
        if (steps is <= 0)
            throw new ArgumentOutOfRangeException(nameof(steps), steps, "steps must be positive when provided.");
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "elapsed cannot be negative.");

        Steps = steps;
        Elapsed = elapsed;
        Notes = notes?.ToArray() ?? [];
    }
}

public sealed record PricingResult
{
    public double Price { get; }
    public Greeks Greeks { get; }
    public string ModelName { get; }
    public PricingDiagnostics Diagnostics { get; }

    public PricingResult(double price, Greeks greeks, string modelName, PricingDiagnostics diagnostics)
    {
        Price = Guard.NonNegativeFinite(price, nameof(price));
        Greeks = greeks ?? throw new ArgumentNullException(nameof(greeks));
        ModelName = string.IsNullOrWhiteSpace(modelName)
            ? throw new ArgumentException("modelName is required.", nameof(modelName))
            : modelName;
        Diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
    }
}
