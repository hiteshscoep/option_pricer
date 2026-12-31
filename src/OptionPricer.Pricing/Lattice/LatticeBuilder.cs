using OptionPricer.Domain;

namespace OptionPricer.Pricing;

public sealed record LatticeNode(
    int Step,
    int UpMoves,
    double Spot,
    double Value,
    double Continuation,
    double Intrinsic,
    bool ExercisedEarly)
{
    public bool IsTerminal(int steps) => Step == steps;
}

public sealed record BinomialTree(VanillaOption Option, LatticeParameters Parameters, IReadOnlyList<IReadOnlyList<LatticeNode>> Levels)
{
    public double RootValue => Levels[0][0].Value;

    public IEnumerable<LatticeNode> Nodes => Levels.SelectMany(level => level);
}

public interface ILatticeBuilder
{
    BinomialTree Build(VanillaOption option, MarketSnapshot market, int steps);
}

public sealed class LatticeBuilder(IDayCounter dayCounter) : ILatticeBuilder
{
    public const int MaxSteps = 15;

    private readonly IDayCounter _dayCounter = dayCounter ?? throw new ArgumentNullException(nameof(dayCounter));

    public BinomialTree Build(VanillaOption option, MarketSnapshot market, int steps)
    {
        ArgumentNullException.ThrowIfNull(option);
        ArgumentNullException.ThrowIfNull(market);
        if (steps is < 1 or > MaxSteps)
            throw new ArgumentOutOfRangeException(nameof(steps), steps, $"Tree visualization supports 1 to {MaxSteps} steps.");

        double years = _dayCounter.YearFraction(market.ValuationDate, option.Expiry);
        var lattice = LatticeParameters.Create(market, years, steps);
        var kernel = new LatticeKernel(option, lattice);
        var levels = new LatticeNode[steps + 1][];

        levels[steps] = Enumerable.Range(0, steps + 1)
            .Select(j => new LatticeNode(steps, j, lattice.SpotAt(steps, j), kernel.Terminal(j), 0, kernel.Terminal(j), false))
            .ToArray();

        for (int step = steps - 1; step >= 0; step--)
        {
            var next = levels[step + 1];
            levels[step] = Enumerable.Range(0, step + 1)
                .Select(j =>
                {
                    var v = kernel.Evaluate(step, j, next[j + 1].Value, next[j].Value);
                    return new LatticeNode(step, j, lattice.SpotAt(step, j), v.Value, v.Continuation, v.Intrinsic, v.ExercisedEarly);
                })
                .ToArray();
        }

        return new BinomialTree(option, lattice, levels);
    }
}
