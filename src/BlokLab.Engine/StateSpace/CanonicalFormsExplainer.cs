// Biblioteki: funkcje wymierne, wzory i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>Explains the controllable or the observable canonical form of a transfer function, with the matrices written out and the return to the transfer as a check.</summary>
// Tłumaczy postacie kanoniczne krok po kroku.
public static class CanonicalFormsExplainer
{
    /// <summary>The solution; it is verified by computing <c>C(sI − A)⁻¹B + D</c> back.</summary>
    /// <exception cref="ArgumentException">There is no realization (see <see cref="CanonicalRealization.Of"/>).</exception>
    // Rozwiązanie dla postaci.
    public static Solution Explain(RationalFunction transfer, CanonicalForm form)
    {
        // Współczynniki a, b i D.
        (RationalFunction[] a, RationalFunction[] b, RationalFunction d) = CanonicalRealization.Coefficients(transfer);
        // Model.
        StateSpaceModel model = CanonicalRealization.Of(transfer, form);
        // Rząd.
        int n = a.Length;
        // Kroki.
        List<SolutionStep> steps = [];
        // G(s).
        MathNode g = MathNode.RowOf(new MathNode.Symbol("G"), new MathNode.Group(new MathNode.Symbol("s")));

        // Krok: mianownik unormowany.
        steps.Add(new SolutionStep(steps.Count + 1, "Transmitancja i mianownik unormowany", "ss.canon.normalize",
            new RichTextBuilder().AddText($"Dzielimy licznik i mianownik przez współczynnik przy s^{n}, żeby mianownik miał postać s^{n} + a_{n - 1}·s^{n - 1} + … + a₀.").Build(),
            [MathNode.EquationOf(g, DisplayBuilder.FromRational(transfer))]));

        // Krok: wyraz bezpośredni.
        steps.Add(new SolutionStep(steps.Count + 1, "Wyraz bezpośredni D", "ss.canon.direct",
            new RichTextBuilder().AddText(d.IsZero
                ? "Stopień licznika jest mniejszy od stopnia mianownika, więc D = 0 i licznik zostaje bez zmian."
                : "Stopnie licznika i mianownika są równe: dzielimy licznik przez mianownik, iloraz to D, a reszta (stopnia niższego niż n) daje współczynniki b.").Build(),
            [MathNode.EquationOf(new MathNode.Text("D"), DisplayBuilder.FromRational(d))]));

        // Krok: współczynniki.
        steps.Add(new SolutionStep(steps.Count + 1, "Współczynniki", "ss.canon.coefficients",
            new RichTextBuilder().AddText("Współczynniki mianownika a₀ … aₙ₋₁ i licznika b₀ … bₙ₋₁ (od najniższej potęgi s).").Build(),
            [.. a.Select((value, i) => MathNode.EquationOf(new MathNode.Text($"a{Sub(i)}"), DisplayBuilder.FromRational(value))), .. b.Select((value, i) => MathNode.EquationOf(new MathNode.Text($"b{Sub(i)}"), DisplayBuilder.FromRational(value)))]));

        // Czy postać sterowalna.
        bool controllable = form == CanonicalForm.Controllable;
        // Krok: macierze.
        steps.Add(new SolutionStep(steps.Count + 1, controllable ? "Postać sterowalna" : "Postać obserwowalna", controllable ? "ss.canon.controllable" : "ss.canon.observable",
            new RichTextBuilder().AddText(controllable
                ? "Postać sterowalna: A ma jedynki nad przekątną i w ostatnim wierszu −a₀ … −aₙ₋₁, B = [0 … 0 1]ᵀ, a C to współczynniki licznika b₀ … bₙ₋₁. Tak powstaje układ, w którym stan to kolejne pochodne wyjścia."
                : "Postać obserwowalna to postać dualna: A = Aₛᵀ, B = Cₛᵀ, C = Bₛᵀ, gdzie indeks s oznacza postać sterowalną. Współczynniki licznika leżą w B, a C = [0 … 0 1].").Build(),
            [Named("A", model.A), Named("B", model.B), Named("C", model.C), Named("D", model.D)]));

        // Co sprawdzone.
        List<string> verified = [];
        // Ostrzeżenia.
        List<string> warnings = [];
        // Sprawdzenie: powrót do transmitancji daje tę samą funkcję.
        if (model.Transfer()[0, 0] == transfer)
        {
            // Zgodne.
            verified.Add("powrót do transmitancji C(sI − A)⁻¹B + D");
        }
        // Inaczej.
        else
        {
            // Ostrzeżenie.
            warnings.Add("Powrót do transmitancji nie dał tej samej funkcji; sprawdź dane.");
        }

        // Rozwiązanie.
        return new Solution(controllable ? "Postać kanoniczna sterowalna" : "Postać kanoniczna obserwowalna", "Realizacja w przestrzeni stanu", steps, MathNode.RowOf(Named("A", model.A), new MathNode.Text("  "), Named("B", model.B), new MathNode.Text("  "), Named("C", model.C), new MathNode.Text("  "), Named("D", model.D)), warnings, verified);
    }

    // Indeks dolny cyframi Unicode.
    private static string Sub(int index) => string.Concat(index.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => (char)('₀' + (c - '0'))));

    // Macierz z nazwą jako równanie.
    private static MathNode Named(string name, RationalMatrix matrix) =>
        MathNode.EquationOf(new MathNode.Text(name), new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c])))))));
}
