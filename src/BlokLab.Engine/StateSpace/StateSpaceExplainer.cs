// Biblioteki: algebra, wzory i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>
/// Explains <c>G(s) = C(sI − A)⁻¹B + D</c> step by step: the matrix <c>sI − A</c>, its determinant (the characteristic polynomial), the adjugate
/// and the inverse, the product with <c>B</c> and <c>C</c>, and the feedthrough. The determinant is checked by expanding along the first row, and the
/// inverse by multiplying it back.
/// </summary>
// Tłumaczy przejście od równań stanu do transmitancji.
public static class StateSpaceExplainer
{
    /// <summary>The solution; for one input and one output the result is the equation <c>G(s) = …</c>, otherwise the transfer matrix.</summary>
    // Rozwiązanie.
    public static Solution Explain(StateSpaceModel model)
    {
        // Model musi być podany.
        ArgumentNullException.ThrowIfNull(model);
        // Zmienna s.
        Symbol s = Symbol.S;
        // sI − A.
        RationalMatrix sMinusA = RationalMatrix.SMinusA(model.A, s);
        // Wyznacznik.
        RationalFunction determinant = sMinusA.Determinant();
        // Kroki.
        List<SolutionStep> steps = [];

        // Krok: równania stanu.
        steps.Add(new SolutionStep(steps.Count + 1, "Równania stanu", "ss.model",
            new RichTextBuilder().AddText($"Układ rzędu {model.Order} ma {model.Inputs} wejść i {model.Outputs} wyjść: ẋ = A·x + B·u, y = C·x + D·u. Transmitancja (macierz transmitancji) to G(s) = C·(sI − A)⁻¹·B + D.").Build(),
            [Named("A", model.A), Named("B", model.B), Named("C", model.C), Named("D", model.D)]));

        // Krok: sI − A.
        steps.Add(new SolutionStep(steps.Count + 1, "Macierz (sI − A)", "ss.smina",
            new RichTextBuilder().AddText("Od macierzy sI (s na przekątnej) odejmujemy A.").Build(),
            [Named("sI − A", sMinusA)]));

        // Krok: wielomian charakterystyczny.
        steps.Add(new SolutionStep(steps.Count + 1, "Wielomian charakterystyczny", "ss.determinant",
            new RichTextBuilder().AddText("Wyznacznik det(sI − A) to wielomian charakterystyczny: jego pierwiastki to wartości własne A, czyli bieguny układu.").Build(),
            [MathNode.EquationOf(new MathNode.Text("det(sI − A)"), DisplayBuilder.FromRational(determinant))]));

        // Wyznacznik zero.
        if (determinant.IsZero)
        {
            // Rozwiązanie bez odwrotności.
            return new Solution("Równania stanu → transmitancja", "C(sI − A)⁻¹B + D", steps, new MathNode.Text("det(sI − A) = 0 tożsamościowo"), ["Macierz sI − A jest osobliwa dla każdego s (wielomian charakterystyczny jest zerem), więc transmitancji nie da się policzyć. Sprawdź macierz A (parametry)."]);
        }

        // Macierz dołączona.
        RationalMatrix adjugate = sMinusA.Adjugate();
        // Odwrotność.
        RationalMatrix inverse = sMinusA.Inverse();
        // Krok: odwrotność.
        steps.Add(new SolutionStep(steps.Count + 1, "Macierz dołączona i odwrotność", "ss.inverse",
            new RichTextBuilder().AddText("Odwrotność to macierz dołączona (transponowana macierz dopełnień algebraicznych) podzielona przez wyznacznik.").Build(),
            [Named("adj(sI − A)", adjugate), Named("(sI − A)⁻¹", inverse)]));

        // (sI − A)⁻¹·B.
        RationalMatrix state = inverse * model.B;
        // C·(sI − A)⁻¹·B.
        RationalMatrix output = model.C * state;
        // Krok: mnożenie.
        steps.Add(new SolutionStep(steps.Count + 1, "Mnożenie przez B i C", "ss.product",
            new RichTextBuilder().AddText("Mnożymy odwrotność przez B z prawej (to jest transformata stanu dla jednostkowych wejść), potem przez C z lewej.").Build(),
            [Named("(sI − A)⁻¹·B", state), Named("C·(sI − A)⁻¹·B", output)]));

        // Dodajemy D.
        RationalMatrix transfer = output + model.D;
        // Krok: D.
        steps.Add(new SolutionStep(steps.Count + 1, "Dodanie D", "ss.feedthrough",
            new RichTextBuilder().AddText(model.D.Equals(RationalMatrix.Zero(model.Outputs, model.Inputs)) ? "D jest zerem, więc transmitancja to C·(sI − A)⁻¹·B." : "Do wyniku dodajemy macierz D (tor bezpośredni z wejścia na wyjście).").Build(),
            [Named("G(s)", transfer)]));

        // Co sprawdzone.
        List<string> verified = [];
        // Ostrzeżenia.
        List<string> warnings = [];
        // Sprawdzenie wyznacznika drugą metodą.
        if (LaplaceExpansion(sMinusA) == determinant)
        {
            // Zgodne.
            verified.Add("rozwinięcie wyznacznika po pierwszym wierszu");
        }
        // Inaczej.
        else
        {
            // Ostrzeżenie.
            warnings.Add("Wyznacznik z eliminacji i z rozwinięcia Laplace'a się różnią; sprawdź macierz A.");
        }

        // Sprawdzenie odwrotności.
        if ((sMinusA * state).Equals(model.B))
        {
            // Zgodne.
            verified.Add("sprawdzenie (sI − A)·X = B");
        }
        // Inaczej.
        else
        {
            // Ostrzeżenie.
            warnings.Add("Sprawdzenie (sI − A)·X = B nie wyszło; sprawdź macierze.");
        }

        // Wynik: G(s) dla jednego wejścia i wyjścia, inaczej macierz.
        MathNode result = model.Inputs == 1 && model.Outputs == 1
            ? MathNode.EquationOf(MathNode.RowOf(new MathNode.Symbol("G"), new MathNode.Group(new MathNode.Symbol("s"))), DisplayBuilder.FromRational(transfer[0, 0]))
            : ToNode(transfer);
        // Rozwiązanie.
        return new Solution("Równania stanu → transmitancja", "C(sI − A)⁻¹B + D", steps, result, warnings, verified);
    }

    // The determinant by expansion along the first row (a second, independent way).
    private static RationalFunction LaplaceExpansion(RationalMatrix matrix)
    {
        // Macierz 1×1.
        if (matrix.RowCount == 1)
        {
            // Element.
            return matrix[0, 0];
        }

        // Suma.
        RationalFunction sum = RationalFunction.Zero;
        // Każda kolumna pierwszego wiersza.
        for (int column = 0; column < matrix.ColumnCount; column++)
        {
            // Element razy minor.
            RationalFunction term = matrix[0, column] * LaplaceExpansion(matrix.Minor(0, column));
            // Znak na przemian.
            sum += column % 2 == 0 ? term : -term;
        }

        // Wynik.
        return sum;
    }

    // Macierz z nazwą jako równanie.
    private static MathNode Named(string name, RationalMatrix matrix) => MathNode.EquationOf(new MathNode.Text(name), ToNode(matrix));

    // Macierz jako wzór.
    private static MathNode ToNode(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c]))))));
}
