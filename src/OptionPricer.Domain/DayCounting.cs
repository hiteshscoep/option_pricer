namespace OptionPricer.Domain;

public interface IDayCounter
{
    string Name { get; }

    double YearFraction(DateOnly start, DateOnly end);
}

public sealed class Actual365Fixed : IDayCounter
{
    public string Name => "ACT/365F";

    public double YearFraction(DateOnly start, DateOnly end) =>
        end >= start
            ? (end.DayNumber - start.DayNumber) / 365.0
            : throw new ArgumentException($"The option expired on {end}, before the valuation date {start}.", nameof(end));
}
