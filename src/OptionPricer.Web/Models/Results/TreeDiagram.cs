using OptionPricer.Pricing;

namespace OptionPricer.Web.Models.Results;

public sealed record DiagramNode(
    int Step,
    int UpMoves,
    double X,
    double Y,
    string SpotLabel,
    string ValueLabel,
    string Tooltip,
    bool IsTerminal,
    bool ExercisedEarly);

public sealed record DiagramEdge(int Step, int FromUpMoves, int ToUpMoves, bool IsUp, double X1, double Y1, double X2, double Y2);

public sealed record TreeDiagram(
    double Width,
    double Height,
    double RootValue,
    bool IsAmerican,
    LatticeParameters Parameters,
    IReadOnlyList<DiagramNode> Nodes,
    IReadOnlyList<DiagramEdge> Edges)
{
    public const double BoxWidth = 96;
    public const double BoxHeight = 40;
    private const double ColumnGap = 132;
    private const double RowGap = 26;
    private const double Margin = 12;

    public double NodeWidth => BoxWidth;

    public double NodeHeight => BoxHeight;

    public static TreeDiagram From(BinomialTree tree)
    {
        int steps = tree.Parameters.Steps;

        (double X, double Y) Position(LatticeNode node) =>
            (Margin + node.Step * ColumnGap, Margin + (steps - (2 * node.UpMoves - node.Step)) * RowGap);

        DiagramEdge Edge(LatticeNode from, int toUpMoves)
        {
            var (x1, y1) = Position(from);
            var (x2, y2) = Position(tree.Levels[from.Step + 1][toUpMoves]);
            return new DiagramEdge(from.Step, from.UpMoves, toUpMoves, toUpMoves > from.UpMoves, x1 + BoxWidth, y1 + BoxHeight / 2, x2, y2 + BoxHeight / 2);
        }

        var nodes = tree.Nodes
            .Select(node =>
            {
                var (x, y) = Position(node);
                return new DiagramNode(
                    node.Step, node.UpMoves, x, y,
                    $"S {node.Spot:F2}", $"V {node.Value:F4}", Tooltip(node, steps),
                    node.IsTerminal(steps), node.ExercisedEarly);
            })
            .ToArray();

        var edges = tree.Nodes
            .Where(node => !node.IsTerminal(steps))
            .SelectMany(node => new[] { Edge(node, node.UpMoves + 1), Edge(node, node.UpMoves) })
            .ToArray();

        return new TreeDiagram(
            2 * Margin + steps * ColumnGap + BoxWidth,
            2 * Margin + 2 * steps * RowGap + BoxHeight,
            tree.RootValue,
            tree.Option.IsAmerican,
            tree.Parameters,
            nodes,
            edges);
    }

    private static string Tooltip(LatticeNode node, int steps)
    {
        string header = $"Step {node.Step}, {node.UpMoves} up moves\nStock price: {node.Spot:F4}\n";
        if (node.IsTerminal(steps))
            return header + $"At expiry the value is the payoff: {node.Intrinsic:F4}";

        string decision = node.ExercisedEarly ? "Exercise now (worth more than holding)" : "Hold the option";
        return header + $"Hold value: {node.Continuation:F4}\nExercise value: {node.Intrinsic:F4}\nDecision: {decision}";
    }
}
