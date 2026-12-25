// Biblioteki: funkcje wymierne, wzory i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>Explains the steady-state error for a step, a ramp and a parabola: the error constants and the final value theorem side by side.</summary>
// Tłumaczy uchyb ustalony dla skoku, rampy i paraboli.
public static class SteadyStateExplainer
{
    /// <summary>The solution with one step per input signal; the result lists the three errors.</summary>
    // Rozwiązanie z trzema sygnałami.
    public static Solution Explain(RationalFunction openLoop)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(openLoop);
        // Nazwy sygnałów.
        string[] names = ["skoku jednostkowego", "rampy jednostkowej", "paraboli jednostkowej"];
        // Wzory ze stałych.
        string[] formulas = ["1/(1 + Kp)", "1/Kv", "1/Ka"];
        // Kroki.
        List<SolutionStep> steps = [];
        // Podsumowanie.
        List<MathNode> summary = [];
        // Ostrzeżenia.
        List<string> warnings = [];
        // Czy obie metody zgodne.
        bool agree = true;
        // Każdy sygnał.
        foreach (TestSignal signal in new[] { TestSignal.Step, TestSignal.Ramp, TestSignal.Parabola })
        {
            // Uchyb dla sygnału.
            SteadyStateResult result = SteadyStateError.OfUnityFeedback(openLoop, signal);
            // Indeks sygnału.
            int index = (int)signal - 1;
            // Symbol e∞.
            MathNode error = new MathNode.Symbol("e", "∞");
            // Wzory kroku.
            List<MathNode> formulasOfStep =
            [
                MathNode.EquationOf(new MathNode.Row(new ValueList<MathNode>([new MathNode.Symbol("E"), new MathNode.Text("/"), new MathNode.Symbol("U")])), DisplayBuilder.FromRational(result.ErrorTransfer)),
                MathNode.EquationOf(error, new MathNode.Text(formulas[index]), Show(result.ByConstants)),
                MathNode.EquationOf(error, new MathNode.Text("lim s·E(s), s → 0"), Show(result.ByLimit)),
            ];
            // Krok dla sygnału.
            steps.Add(new SolutionStep(steps.Count + 1, $"Wymuszenie {names[index]}", "uchyb.signal",
                new RichTextBuilder().AddText("Uchyb liczymy dwiema metodami: ze stałych uchybowych i z twierdzenia o wartości końcowej (to drugie wymaga stabilnego układu zamkniętego).").Build(),
                formulasOfStep));
            // Wynik do podsumowania.
            summary.Add(MathNode.EquationOf(new MathNode.Text($"e∞ ({names[index]})"), Show(result.ByLimit)));
            // Niestabilny.
            if (result.Stable == false)
            {
                // Ostrzeżenie.
                warnings.Add("Układ zamknięty nie jest stabilny, więc uchyb ustalony nie istnieje.");
            }
            // Stabilność zależy od parametrów.
            else if (result.Stable is null)
            {
                // Ostrzeżenie.
                warnings.Add("Stabilność zależy od parametrów: uchyb dotyczy tylko takich wartości, dla których układ zamknięty jest stabilny.");
            }

            // Zgodność metod.
            agree &= result.Agree;
        }

        // Rozwiązanie z podsumowaniem, ostrzeżeniami i metodami sprawdzenia.
        return new Solution("Uchyb ustalony", "Stałe uchybowe i twierdzenie o wartości końcowej", steps,
            new MathNode.Row(new ValueList<MathNode>([.. summary.SelectMany((node, i) => i == 0 ? new[] { node } : new[] { new MathNode.Text(";  "), node })])),
            warnings.Distinct(),
            agree && warnings.Count == 0 ? ["stałe uchybowe", "twierdzenie o wartości końcowej"] : null);
    }

    // Wartość uchybu jako wzór.
    private static MathNode Show(SteadyStateValue value) => value.Kind switch
    {
        // Skończona.
        SteadyStateKind.Finite => DisplayBuilder.FromRational(value.Value!),
        // Nieskończona.
        SteadyStateKind.Infinite => new MathNode.Text("∞"),
        // Brak.
        _ => new MathNode.Text("brak"),
    };
}
