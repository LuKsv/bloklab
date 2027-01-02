// Biblioteki: algebra, wzory, teoria i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The whole solution of a mechanical task (MEC-008): the theory, „Dane”, the parts in the order of the classes (the equation of
/// motion and the transfer function, the response, the state equations) and „Wynik”.
/// </summary>
// Całe rozwiązanie zadania mechanicznego.
public static class MechanicalSolutionBuilder
{
    /// <summary>Builds the solution; throws <see cref="ArgumentException"/> with a Polish message when the task is not correct.</summary>
    // Buduje rozwiązanie.
    public static Solution Build(MechanicalTask task, bool theory = true)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Układ.
        MechanicalSystem system = task.System;
        // Błędy układu.
        if (system.Validate() is { IsEmpty: false } errors)
        {
            // Polski komunikat.
            throw new ArgumentException(string.Join(" ", errors), nameof(task));
        }

        // Części rozwiązania.
        List<(string Part, Solution Solution)> parts = [];
        // Równanie i transmitancja.
        if (task.Questions.HasFlag(MechanicalQuestion.Equation) || task.Questions.HasFlag(MechanicalQuestion.Transfer))
        {
            // Tok z zeszytu.
            Solution motion = MechanicalExplainer.Explain(system) ?? throw new ArgumentException("Równania punktów nie mają jednego rozwiązania: sprawdź, czy każdy punkt jest połączony ze ścianą albo z wejściem.", nameof(task));
            // Część.
            parts.Add((task.Questions.HasFlag(MechanicalQuestion.Transfer) ? "Transmitancja" : "Równanie", motion));
        }

        // Odpowiedź.
        MechanicalResponse? response = task.Questions.HasFlag(MechanicalQuestion.Response) ? MechanicalResponse.Solve(task) : null;
        // Część odpowiedzi.
        if (response is not null)
        {
            // Dodajemy.
            parts.Add(("Odpowiedź", response.Solution));
        }

        // Równania stanu.
        Solution? state = task.Questions.HasFlag(MechanicalQuestion.StateSpace) ? MechanicalStateSpace.Explain(system) : null;
        // Część równań stanu.
        if (state is not null)
        {
            // Dodajemy.
            parts.Add(("Równania stanu", state));
        }

        // Kroki.
        List<SolutionStep> steps = [];
        // Wstęp teoretyczny.
        if (theory)
        {
            // Teoria.
            steps.Add(Intro(task, response));
        }

        // Dane.
        steps.Add(Data(steps.Count + 1, task));
        // Kroki części.
        foreach ((string part, Solution solution) in parts)
        {
            // Każdy krok bez teorii.
            foreach (SolutionStep step in solution.Steps.Where(step => step.Kind != StepKind.Theory))
            {
                // Krok z nazwą części.
                steps.Add(new SolutionStep(steps.Count + 1, $"{part}: {step.Title}", step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
            }
        }

        // Uwagi.
        List<string> notes = [];
        // Brak równań stanu w zwykłej postaci.
        if (task.Questions.HasFlag(MechanicalQuestion.StateSpace) && state is null)
        {
            // Uwaga.
            notes.Add("Równań stanu w postaci ẋ = A·x + B·u nie da się tu zapisać: tłumik łączy się z punktem o zadanym przemieszczeniu (albo sprężyna z punktem o zadanej prędkości), więc potrzebna byłaby pochodna (albo całka) wejścia.");
        }

        // Krok uwag.
        if (notes.Count > 0)
        {
            // Uwagi.
            steps.Add(SolutionBlocks.Notes(steps.Count + 1, notes));
        }

        // Wyniki części.
        List<MathNode> results = [.. parts.Select(part => part.Solution.Result is MathNode.Boxed boxed ? boxed.Inner : part.Solution.Result)];
        // Pozostałe wyjścia odpowiedzi.
        if (response is not null)
        {
            // Każde następne wyjście.
            for (int index = 1; index < response.Outputs.Length; index++)
            {
                // Przebieg.
                results.Add(MathNode.EquationOf(new MathNode.Function(TextFormatter.Format(Laplace.Equations.LinearOde.SymbolOf(system.Outputs[index].Label)), new MathNode.Symbol("t")), Laplace.Time.TimeFolding.Of(response.Outputs[index]) ?? response.Outputs[index].ToMathNode()));
            }
        }

        // Krok wyniku.
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "blocks.result", new RichTextBuilder().AddText("Odpowiedzi na pytania zadania.").Build(), results, kind: StepKind.Result));
        // Ostrzeżenia.
        string[] warnings = [.. parts.SelectMany(part => part.Solution.Warnings).Distinct()];
        // Sprawdzenia.
        string[] verified = [.. parts.SelectMany(part => part.Solution.VerifiedBy).Distinct()];
        // Rozwiązanie.
        return new Solution($"Układ mechaniczny: wyjście {TextFormatter.Format(Laplace.Equations.LinearOde.SymbolOf(system.Output!.Label))}", "Układ mechaniczny", steps, MathNode.RowOf(results), warnings, verified);
    }

    // Wstęp teoretyczny.
    private static SolutionStep Intro(MechanicalTask task, MechanicalResponse? response)
    {
        // Sekcje.
        List<string> ids = ["elements", "motion"];
        // Transmitancja.
        if (task.Questions.HasFlag(MechanicalQuestion.Transfer) || task.Questions.HasFlag(MechanicalQuestion.Equation))
        {
            // Sekcja.
            ids.Add("transfer");
        }

        // Odpowiedź.
        if (response is not null)
        {
            // Sekcja.
            ids.Add("response");
        }

        // Równania stanu.
        if (task.Questions.HasFlag(MechanicalQuestion.StateSpace))
        {
            // Sekcja.
            ids.Add("state");
        }

        // Treść.
        RichTextBuilder body = new();
        // Wzory.
        List<MathNode> formulas = [];
        // Każda sekcja.
        foreach (TheorySection section in ids.Select(MechanicalTheory.Section))
        {
            // Tytuł i opis.
            body.AddStrong(section.Title + ". ").AddText(section.Explanation + " ");
            // Wzory.
            formulas.AddRange(section.Formulas);
        }

        // Krok.
        return new SolutionStep(1, "Wstęp teoretyczny", TheoryIntroBuilder.RuleId, body.Build(), formulas, kind: StepKind.Theory);
    }

    // Dane zadania.
    private static SolutionStep Data(int number, MechanicalTask task)
    {
        // Układ.
        MechanicalSystem system = task.System;
        // Wejście.
        MechanicalInput input = system.Input!;
        // Pytania.
        string asked = string.Join(", ", new[]
        {
            // Równanie.
            task.Questions.HasFlag(MechanicalQuestion.Equation) ? "równanie ruchu i równanie wejścia-wyjścia" : null,
            // Transmitancja.
            task.Questions.HasFlag(MechanicalQuestion.Transfer) ? "transmitancja G(s)" : null,
            // Odpowiedź.
            task.Questions.HasFlag(MechanicalQuestion.Response) ? "odpowiedź na wymuszenie" : null,
            // Stan.
            task.Questions.HasFlag(MechanicalQuestion.StateSpace) ? "równania stanu i wyjścia" : null,
        }.OfType<string>());
        // Opis wejścia.
        string inputText = input.Kind switch
        {
            // Przemieszczenie.
            MechanicalInputKind.Displacement => $"przemieszczenie punktu {input.Point}",
            // Prędkość.
            MechanicalInputKind.Velocity => $"prędkość punktu {input.Point}",
            // Siła.
            _ => $"siła {input.Name} w punkcie {input.Point}",
        };
        // Dane liczbowe.
        List<MathNode> given = [];
        // Wymuszenie.
        if (task.Forcing is { } forcing)
        {
            // x(t) = …
            given.Add(MathNode.EquationOf(new MathNode.Function(TextFormatter.Format(MechanicalSignals.InputSignal(input)), new MathNode.Symbol("t")), forcing.ToMathNode()));
        }

        // Wartości inne niż symbol z nazwy.
        foreach (MechanicalPart part in system.Parts.Where(part => !Symbol.TryCreate(part.Name, out Symbol? symbol, out _) || part.Value != RationalFunction.Of(symbol)))
        {
            // Nazwa = wartość.
            given.Add(MathNode.EquationOf(MechanicalSignals.Dotted(part.Name), CircuitTransfer.Display(part.Value)));
        }

        // Dane.
        return SolutionBlocks.Data(number, $"Wejście: {inputText}. Wyjście: {string.Join(", ", system.Outputs.Select(output => output.Notation))}. Szukamy: {asked}.", [.. given]);
    }
}
