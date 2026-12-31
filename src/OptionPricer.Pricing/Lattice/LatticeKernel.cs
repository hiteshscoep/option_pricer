using OptionPricer.Domain;

namespace OptionPricer.Pricing;

internal readonly record struct NodeValue(double Value, double Continuation, double Intrinsic, bool ExercisedEarly);

internal readonly struct LatticeKernel(VanillaOption option, LatticeParameters lattice)
{
    public double Terminal(int upMoves) => Payoff.Intrinsic(option, lattice.SpotAt(lattice.Steps, upMoves));

    public NodeValue Evaluate(int step, int upMoves, double valueIfUp, double valueIfDown)
    {
        double p = lattice.UpProbability;
        double continuation = lattice.DiscountPerStep * (p * valueIfUp + (1 - p) * valueIfDown);
        double intrinsic = Payoff.Intrinsic(option, lattice.SpotAt(step, upMoves));
        bool exercise = option.IsAmerican && intrinsic > continuation;
        return new NodeValue(exercise ? intrinsic : continuation, continuation, intrinsic, exercise);
    }
}
