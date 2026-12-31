namespace OptionPricer.Domain;

public enum OptionRight { Call, Put }

public enum ExerciseStyle { European, American }

public sealed record VanillaOption
{
    public double Strike { get; }
    public DateOnly Expiry { get; }
    public OptionRight Right { get; }
    public ExerciseStyle Style { get; }

    public VanillaOption(double strike, DateOnly expiry, OptionRight right, ExerciseStyle style)
    {
        Strike = Guard.PositiveFinite(strike, nameof(strike));
        Expiry = expiry;
        Right = right;
        Style = style;
    }

    public bool IsCall => Right == OptionRight.Call;

    public VanillaOption WithStyle(ExerciseStyle style) => new(Strike, Expiry, Right, style);

    public bool IsAmerican => Style == ExerciseStyle.American;
}
