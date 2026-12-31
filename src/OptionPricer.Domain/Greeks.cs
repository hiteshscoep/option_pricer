namespace OptionPricer.Domain;

public enum GreekMethod { Analytical, Tree, FiniteDifference }

public sealed record Greeks
{
    public double Delta { get; }
    public double Gamma { get; }
    public double Vega { get; }
    public double Theta { get; }
    public double Rho { get; }
    public GreekMethod Method { get; }

    public Greeks(double delta, double gamma, double vega, double theta, double rho, GreekMethod method)
    {
        Delta = Guard.Finite(delta, nameof(delta));
        Gamma = Guard.Finite(gamma, nameof(gamma));
        Vega = Guard.Finite(vega, nameof(vega));
        Theta = Guard.Finite(theta, nameof(theta));
        Rho = Guard.Finite(rho, nameof(rho));
        Method = method;
    }

    public static Greeks DeltaOnly(double delta, GreekMethod method) => new(delta, 0, 0, 0, 0, method);
}
