namespace OptionPricer.Domain;

internal static class Guard
{
    public static double PositiveFinite(double value, string paramName) =>
        double.IsFinite(value) && value > 0 ? value : throw OutOfRange(value, paramName, "a positive, finite number");

    public static double NonNegativeFinite(double value, string paramName) =>
        double.IsFinite(value) && value >= 0 ? value : throw OutOfRange(value, paramName, "zero or a positive, finite number");

    public static double Finite(double value, string paramName) =>
        double.IsFinite(value) ? value : throw OutOfRange(value, paramName, "a finite number");

    private static ArgumentOutOfRangeException OutOfRange(double value, string paramName, string requirement) =>
        new(paramName, value, $"{paramName} must be {requirement}.");
}
