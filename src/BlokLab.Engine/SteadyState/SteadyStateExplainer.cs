using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.SteadyState;

/// <summary>Explains the steady-state error for a step, a ramp and a parabola: the error constants and the final value theorem side by side.</summary>
public static class SteadyStateExplainer
{
    /// <summary>The solution with one step per input signal; the result lists the three errors.</summary>
    public static Solution Explain(RationalFunction openLoop)
    {
        ArgumentNullException.ThrowIfNull(openLoop);
        string[] names = ["skoku jednostkowego", "rampy jednostkowej", "paraboli jednostkowej"];
        string[] formulas = ["1/(1 + Kp)", "1/Kv", "1/Ka"];
        List<SolutionStep> steps = [];
        List<MathNode> summary = [];
        List<string> warnings = [];
        bool agree = true;
        foreach (TestSignal signal in new[] { TestSignal.Step, TestSignal.Ramp, TestSignal.Parabola })
        {
            SteadyStateResult result = SteadyStateError.OfUnityFeedback(openLoop, signal);
            int index = (int)signal - 1;
            MathNode error = new MathNode.Symbol("e", "∞");
            List<MathNode> formulasOfStep =
            [
                MathNode.EquationOf(new MathNode.Row(new ValueList<MathNode>([new MathNode.Symbol("E"), new MathNode.Text("/"), new MathNode.Symbol("U")])), DisplayBuilder.FromRational(result.ErrorTransfer)),
                MathNode.EquationOf(error, new MathNode.Text(formulas[index]), Show(result.ByConstants)),
                MathNode.EquationOf(error, new MathNode.Text("lim s·E(s), s → 0"), Show(result.ByLimit)),
            ];
            steps.Add(new SolutionStep(steps.Count + 1, $"Wymuszenie {names[index]}", "uchyb.signal",
                new RichTextBuilder().AddText("Uchyb liczymy dwiema metodami: ze stałych uchybowych i z twierdzenia o wartości końcowej (to drugie wymaga stabilnego układu zamkniętego).").Build(),
                formulasOfStep));
            summary.Add(MathNode.EquationOf(new MathNode.Text($"e∞ ({names[index]})"), Show(result.ByLimit)));
            if (result.Stable == false)
            {
                warnings.Add("Układ zamknięty nie jest stabilny, więc uchyb ustalony nie istnieje.");
            }
            else if (result.Stable is null)
            {
                warnings.Add("Stabilność zależy od parametrów: uchyb dotyczy tylko takich wartości, dla których układ zamknięty jest stabilny.");
            }

            agree &= result.Agree;
        }

        return new Solution("Uchyb ustalony", "Stałe uchybowe i twierdzenie o wartości końcowej", steps,
            new MathNode.Row(new ValueList<MathNode>([.. summary.SelectMany((node, i) => i == 0 ? new[] { node } : new[] { new MathNode.Text(";  "), node })])),
            warnings.Distinct(),
            agree && warnings.Count == 0 ? ["stałe uchybowe", "twierdzenie o wartości końcowej"] : null);
    }

    private static MathNode Show(SteadyStateValue value) => value.Kind switch
    {
        SteadyStateKind.Finite => DisplayBuilder.FromRational(value.Value!),
        SteadyStateKind.Infinite => new MathNode.Text("∞"),
        _ => new MathNode.Text("brak"),
    };
}
