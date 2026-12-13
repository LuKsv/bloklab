using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.StateSpace;

/// <summary>
/// Explains <c>G(s) = C(sI − A)⁻¹B + D</c> step by step: the matrix <c>sI − A</c>, its determinant (the characteristic polynomial), the adjugate
/// and the inverse, the product with <c>B</c> and <c>C</c>, and the feedthrough. The determinant is checked by expanding along the first row, and the
/// inverse by multiplying it back.
/// </summary>
public static class StateSpaceExplainer
{
    /// <summary>The solution; for one input and one output the result is the equation <c>G(s) = …</c>, otherwise the transfer matrix.</summary>
    public static Solution Explain(StateSpaceModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Symbol s = Symbol.S;
        RationalMatrix sMinusA = RationalMatrix.SMinusA(model.A, s);
        RationalFunction determinant = sMinusA.Determinant();
        List<SolutionStep> steps = [];

        steps.Add(new SolutionStep(steps.Count + 1, "Równania stanu", "ss.model",
            new RichTextBuilder().AddText($"Układ rzędu {model.Order} ma {model.Inputs} wejść i {model.Outputs} wyjść: ẋ = A·x + B·u, y = C·x + D·u. Transmitancja (macierz transmitancji) to G(s) = C·(sI − A)⁻¹·B + D.").Build(),
            [Named("A", model.A), Named("B", model.B), Named("C", model.C), Named("D", model.D)]));

        steps.Add(new SolutionStep(steps.Count + 1, "Macierz (sI − A)", "ss.smina",
            new RichTextBuilder().AddText("Od macierzy sI (s na przekątnej) odejmujemy A.").Build(),
            [Named("sI − A", sMinusA)]));

        steps.Add(new SolutionStep(steps.Count + 1, "Wielomian charakterystyczny", "ss.determinant",
            new RichTextBuilder().AddText("Wyznacznik det(sI − A) to wielomian charakterystyczny: jego pierwiastki to wartości własne A, czyli bieguny układu.").Build(),
            [MathNode.EquationOf(new MathNode.Text("det(sI − A)"), DisplayBuilder.FromRational(determinant))]));

        if (determinant.IsZero)
        {
            return new Solution("Równania stanu → transmitancja", "C(sI − A)⁻¹B + D", steps, new MathNode.Text("det(sI − A) = 0 tożsamościowo"), ["Macierz sI − A jest osobliwa dla każdego s (wielomian charakterystyczny jest zerem), więc transmitancji nie da się policzyć. Sprawdź macierz A (parametry)."]);
        }

        RationalMatrix adjugate = sMinusA.Adjugate();
        RationalMatrix inverse = sMinusA.Inverse();
        steps.Add(new SolutionStep(steps.Count + 1, "Macierz dołączona i odwrotność", "ss.inverse",
            new RichTextBuilder().AddText("Odwrotność to macierz dołączona (transponowana macierz dopełnień algebraicznych) podzielona przez wyznacznik.").Build(),
            [Named("adj(sI − A)", adjugate), Named("(sI − A)⁻¹", inverse)]));

        RationalMatrix state = inverse * model.B;
        RationalMatrix output = model.C * state;
        steps.Add(new SolutionStep(steps.Count + 1, "Mnożenie przez B i C", "ss.product",
            new RichTextBuilder().AddText("Mnożymy odwrotność przez B z prawej (to jest transformata stanu dla jednostkowych wejść), potem przez C z lewej.").Build(),
            [Named("(sI − A)⁻¹·B", state), Named("C·(sI − A)⁻¹·B", output)]));

        RationalMatrix transfer = output + model.D;
        steps.Add(new SolutionStep(steps.Count + 1, "Dodanie D", "ss.feedthrough",
            new RichTextBuilder().AddText(model.D.Equals(RationalMatrix.Zero(model.Outputs, model.Inputs)) ? "D jest zerem, więc transmitancja to C·(sI − A)⁻¹·B." : "Do wyniku dodajemy macierz D (tor bezpośredni z wejścia na wyjście).").Build(),
            [Named("G(s)", transfer)]));

        List<string> verified = [];
        List<string> warnings = [];
        if (LaplaceExpansion(sMinusA) == determinant)
        {
            verified.Add("rozwinięcie wyznacznika po pierwszym wierszu");
        }
        else
        {
            warnings.Add("Wyznacznik z eliminacji i z rozwinięcia Laplace'a się różnią; sprawdź macierz A.");
        }

        if ((sMinusA * state).Equals(model.B))
        {
            verified.Add("sprawdzenie (sI − A)·X = B");
        }
        else
        {
            warnings.Add("Sprawdzenie (sI − A)·X = B nie wyszło; sprawdź macierze.");
        }

        MathNode result = model.Inputs == 1 && model.Outputs == 1
            ? MathNode.EquationOf(MathNode.RowOf(new MathNode.Symbol("G"), new MathNode.Group(new MathNode.Symbol("s"))), DisplayBuilder.FromRational(transfer[0, 0]))
            : ToNode(transfer);
        return new Solution("Równania stanu → transmitancja", "C(sI − A)⁻¹B + D", steps, result, warnings, verified);
    }

    // The determinant by expansion along the first row (a second, independent way).
    private static RationalFunction LaplaceExpansion(RationalMatrix matrix)
    {
        if (matrix.RowCount == 1)
        {
            return matrix[0, 0];
        }

        RationalFunction sum = RationalFunction.Zero;
        for (int column = 0; column < matrix.ColumnCount; column++)
        {
            RationalFunction term = matrix[0, column] * LaplaceExpansion(matrix.Minor(0, column));
            sum += column % 2 == 0 ? term : -term;
        }

        return sum;
    }

    private static MathNode Named(string name, RationalMatrix matrix) => MathNode.EquationOf(new MathNode.Text(name), ToNode(matrix));

    private static MathNode ToNode(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c]))))));
}
