namespace OptionPricer.Domain;

public sealed record MarketSnapshot
{
    public DateOnly ValuationDate { get; }
    public double Spot { get; }
    public double Rate { get; }
    public double DividendYield { get; }
    public double Volatility { get; }

    public MarketSnapshot(DateOnly valuationDate, double spot, double rate, double dividendYield, double volatility)
    {
        ValuationDate = valuationDate;
        Spot = Guard.PositiveFinite(spot, nameof(spot));
        Rate = Guard.Finite(rate, nameof(rate));
        DividendYield = Guard.Finite(dividendYield, nameof(dividendYield));
        Volatility = Guard.PositiveFinite(volatility, nameof(volatility));
    }

    public MarketSnapshot WithSpot(double spot) => new(ValuationDate, spot, Rate, DividendYield, Volatility);

    public MarketSnapshot WithRate(double rate) => new(ValuationDate, Spot, rate, DividendYield, Volatility);

    public MarketSnapshot WithVolatility(double volatility) => new(ValuationDate, Spot, Rate, DividendYield, volatility);

    public MarketSnapshot WithValuationDate(DateOnly date) => new(date, Spot, Rate, DividendYield, Volatility);
}
