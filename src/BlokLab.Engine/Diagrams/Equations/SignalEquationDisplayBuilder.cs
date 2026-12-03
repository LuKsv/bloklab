using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Converts signal equations to notebook-style math display trees.</summary>
public static class SignalEquationDisplayBuilder
{
    /// <summary>Builds an equation node with adjacent symbols for block products.</summary>
    /// <param name="equation">Signal equation to display.</param>
    /// <returns>An equation with signed input terms.</returns>
    public static MathNode.Equation Build(SignalEquation equation)
    {
        ArgumentNullException.ThrowIfNull(equation);
        MathNode left = ToDisplaySymbol(equation.Name);
        MathNode right = equation.Terms.Length == 1 && equation.Terms[0].Sign == Engine.Diagrams.Sign.Plus
            ? TermNode(equation.Terms[0])
            : new MathNode.Sum(new ValueList<MathNode.SumTerm>(equation.Terms.Select(term =>
                new MathNode.SumTerm(term.Sign == Engine.Diagrams.Sign.Minus, TermNode(term)))));
        return MathNode.EquationOf(left, right);
    }

    private static MathNode TermNode(SignalTerm term)
    {
        List<MathNode> factors = [.. term.Gain.Factors.Select(factor => MathNode.FromSymbol(factor.Symbol))];
        factors.Add(ToDisplaySymbol(term.SourceName));
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    private static MathNode ToDisplaySymbol(string name) =>
        Symbol.TryCreate(name, out Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(name);
}
