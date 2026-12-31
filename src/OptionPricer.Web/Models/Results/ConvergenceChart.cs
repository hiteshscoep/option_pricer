using OptionPricer.Pricing;

namespace OptionPricer.Web.Models.Results;

public sealed record ChartPoint(int Steps, double X, double Y, string Tooltip);

public sealed record ConvergenceChart(
    IReadOnlyList<ChartPoint> Points,
    double? ReferenceY,
    double? ReferencePrice,
    double FinalPrice,
    double MinPrice,
    double MaxPrice,
    int MinSteps,
    int MaxSteps)
{
    public const double CanvasWidth = 640;
    public const double CanvasHeight = 260;
    public const double CanvasPadding = 52;

    public double Width => CanvasWidth;

    public double Height => CanvasHeight;

    public double Padding => CanvasPadding;

    public string Polyline => string.Join(" ", Points.Select(p => $"{p.X:F1},{p.Y:F1}"));

    public static ConvergenceChart From(ConvergenceSeries series)
    {
        var prices = series.Points.Select(p => p.Price).ToList();
        if (series.AnalyticalPrice is { } analytical) prices.Add(analytical);

        double spread = Math.Max(prices.Max() - prices.Min(), 1e-6);
        double low = prices.Min() - 0.08 * spread;
        double high = prices.Max() + 0.08 * spread;
        int minSteps = series.Points.Min(p => p.Steps);
        int maxSteps = series.Points.Max(p => p.Steps);

        double X(int steps) => maxSteps == minSteps
            ? CanvasPadding
            : CanvasPadding + (steps - minSteps) / (double)(maxSteps - minSteps) * (CanvasWidth - 2 * CanvasPadding);
        double Y(double price) => CanvasHeight - CanvasPadding - (price - low) / (high - low) * (CanvasHeight - 2 * CanvasPadding);

        var points = series.Points
            .Select(p => new ChartPoint(p.Steps, X(p.Steps), Y(p.Price), $"{p.Steps} steps: {p.Price:F6}"))
            .ToArray();

        return new ConvergenceChart(
            points,
            series.AnalyticalPrice is { } reference ? Y(reference) : null,
            series.AnalyticalPrice,
            series.Points[^1].Price,
            low,
            high,
            minSteps,
            maxSteps);
    }
}
