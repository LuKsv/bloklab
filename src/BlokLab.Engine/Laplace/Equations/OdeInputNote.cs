// Kolekcje niezmienne; potem przestrzenie nazw algebry, wzorów i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The step „Uwagi” for a derivative of a named input on the right side (<c>x″ + 3x′ + 2x = u′ + u</c>, LRR-014): the
/// derivatives of the signal for t &gt; 0, the transform of a derivative with the values in 0⁺ (W5) and, for a signal
/// with a jump at 0 such as 1(t), why there is no impulse when the conditions are given in 0⁺.
/// </summary>
// Krok „Uwagi”: pochodne sygnału wejściowego i warunki u(0⁺).
public static class OdeInputNote
{
    /// <summary>The rule id of the step.</summary>
    // Identyfikator reguły kroku.
    public const string RuleId = "uwagi.wymuszenie";

    /// <summary>The step for the inputs of the equation used with a derivative; null when there is none.</summary>
    // Krok uwag albo null, gdy żaden sygnał nie ma pochodnej.
    public static SolutionStep? Step(int number, LinearOde ode)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Sygnały z pochodną.
        ImmutableArray<OdeInput> derived = [.. ode.Inputs.Where(i => i.Order > 0)];
        // Brak…
        if (derived.IsEmpty)
        {
            // …bez kroku.
            return null;
        }

        // Wzory.
        List<MathNode> formulas = [];
        // Opis.
        RichTextBuilder body = new RichTextBuilder()
            .AddText("Po prawej stronie jest pochodna sygnału wejściowego. Liczymy ją dla t > 0 i podstawiamy jako znaną funkcję czasu; ")
            .AddText("w transformacie każda pochodna sygnału odejmuje jego wartości w 0⁺, tak samo jak pochodna niewiadomej (W5): ");
        // Dla każdego sygnału…
        foreach (OdeInput input in derived)
        {
            // …symbol…
            MathNode symbol = LinearOde.SymbolOf(input.Name);
            // …sam sygnał…
            formulas.Add(MathNode.EquationOf(Of(symbol, 0), TimeDisplay.Sum(input.Signal)));
            // …jego pochodne dla t > 0…
            for (int k = 1; k <= input.Order; k++)
            {
                // …pochodna rzędu k.
                formulas.Add(MathNode.RowOf(MathNode.EquationOf(Of(symbol, k), TimeDisplay.Sum(TimeCalculus.Derivative(input.Signal, k))), new MathNode.Text("  dla t > 0")));
            }

            // …wartości w 0⁺ potrzebne w W5…
            for (int j = 0; j < input.Order; j++)
            {
                // …u⁽ʲ⁾(0⁺).
                formulas.Add(MathNode.EquationOf(AtZero(symbol, j), ParamValue.Signed(TimeCalculus.ValueAtZero(TimeCalculus.Derivative(input.Signal, j)))));
            }
        }

        // Wzór W5 dla pierwszego sygnału.
        MathNode first = LinearOde.SymbolOf(derived[0].Name);
        // Transformata pierwszego sygnału.
        MathNode transform = new MathNode.Evaluated(LinearOde.SymbolOf(char.ToUpperInvariant(derived[0].Name[0]) + derived[0].Name[1..]), SDisplay.S);
        // ℒ{u′} = s·U(s) − u(0⁺).
        body.AddMath(MathNode.EquationOf(
            new MathNode.Function("ℒ", Of(first, 1), FunctionBrackets.Curly),
            MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(SDisplay.S, transform)), MathNode.Minus(AtZero(first, 0))))).AddText(".");
        // Sygnały ze skokiem w 0…
        foreach (OdeInput input in derived.Where(i => Enumerable.Range(0, i.Order).Any(j => !TimeCalculus.ValueAtZero(TimeCalculus.Derivative(i.Signal, j)).IsZero)))
        {
            // …wyjaśnienie: impuls od skoku już jest w warunkach 0⁺.
            body.AddText($" Sygnał {input.Name} ma skok w chwili 0 (przed startem jest równy 0), więc w sensie uogólnionym jego pochodna zawiera impuls δ(t). ")
                .AddText("Warunki początkowe z zadania są w 0⁺, czyli już po tym impulsie, dlatego liczymy z wartością w 0⁺ i impulsu nie dodajemy osobno; ")
                .AddText($"przy warunkach w 0⁻ impuls zmieniłby skokowo pochodne {ode.Unknown}.");
        }

        // Krok uwag.
        return new SolutionStep(number, "Uwagi: pochodna wymuszenia i wartości w 0⁺", RuleId, body.Build(), formulas, kind: StepKind.Notes);
    }

    // u, u′, u″ jako funkcja czasu.
    private static MathNode Of(MathNode symbol, int order) =>
        new MathNode.Evaluated(order == 0 ? symbol : new MathNode.Derivative(symbol, order), new MathNode.Symbol("t"));

    // u⁽ʲ⁾(0⁺).
    private static MathNode AtZero(MathNode symbol, int order) =>
        new MathNode.Evaluated(order == 0 ? symbol : new MathNode.Derivative(symbol, order), new MathNode.OneSided(new MathNode.Number(BigRational.Zero)));
}
