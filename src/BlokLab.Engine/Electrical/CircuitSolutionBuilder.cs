// Biblioteki: kultura liczb, algebra, wzory, teoria i rozwiązania.
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// One solution of an electrical task (ELE-008): „Wstęp teoretyczny” with the sections of §13 the task needs, „Dane”, then the
/// parts asked in „policz:” in the order of the classes (equation, transfer function, response with the voltages of the other
/// parts, state equations), each with its checks, and „Wynik” with every answer.
/// </summary>
// Składa całe rozwiązanie zadania z obwodem.
public static class CircuitSolutionBuilder
{
    /// <summary>The whole solution of the task; a Polish message in the exception when a part cannot be solved.</summary>
    // Całe rozwiązanie zadania.
    public static Solution Build(CircuitTask task, bool theory = true)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Obwód.
        Circuit circuit = task.Circuit;
        // Obwód musi być poprawny.
        if (circuit.Validate() is { IsEmpty: false } errors)
        {
            // Wszystkie błędy.
            throw new ArgumentException(string.Join(" ", errors), nameof(task));
        }

        // Części rozwiązania: tytuł części i rozwiązanie.
        List<(string Part, Solution Solution)> parts = [];
        // Transmitancja jednego oczka tokiem z zajęć (zawiera też równanie wejścia-wyjścia).
        Solution? loop = task.Questions.HasFlag(CircuitQuestion.Transfer) ? CircuitLoopTransfer.Explain(circuit) : null;
        // Równanie osobno tylko bez toku z oczka.
        if (task.Questions.HasFlag(CircuitQuestion.Equation) && loop is null)
        {
            // Część.
            parts.Add(("Równanie", CircuitEquation.Explain(circuit)));
        }

        // Transmitancja.
        if (task.Questions.HasFlag(CircuitQuestion.Transfer))
        {
            // Część: tok z oczka albo metoda ogólna (dzielnik, węzły).
            parts.Add(("Transmitancja", loop ?? CircuitTransfer.Explain(circuit)));
        }

        // Odpowiedź.
        CircuitResponse? response = task.Questions.HasFlag(CircuitQuestion.Response) ? CircuitResponse.Solve(task) : null;
        // Część odpowiedzi.
        if (response is not null)
        {
            // Część.
            parts.Add(("Odpowiedź", response.Solution));
        }

        // Równania stanu.
        CircuitStateSpace? space = task.Questions.HasFlag(CircuitQuestion.StateSpace) ? CircuitStateSpace.Of(circuit) : null;
        // Część stanu.
        if (space is not null)
        {
            // Część.
            parts.Add(("Równania stanu", CircuitStateSpace.Explain(circuit)));
        }

        // Kroki.
        List<SolutionStep> steps = [];
        // Wstęp teoretyczny.
        if (theory)
        {
            // Krok wstępu.
            steps.Add(Intro(task, response));
        }

        // Dane.
        steps.Add(Data(steps.Count + 1, task));
        // Kroki części (bez ich wstępów).
        foreach ((string part, Solution solution) in parts)
        {
            // Każdy krok z nazwą części.
            foreach (SolutionStep step in solution.Steps.Where(step => step.Kind != StepKind.Theory))
            {
                // Nowy numer i tytuł z częścią.
                steps.Add(new SolutionStep(steps.Count + 1, $"{part}: {step.Title}", step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
            }
        }

        // Wyniki części.
        List<MathNode> results = [.. parts.Select(part => part.Solution.Result is MathNode.Boxed boxed ? boxed.Inner : part.Solution.Result)];
        // Napięcia pozostałych elementów.
        if (response is not null)
        {
            // Każde napięcie.
            results.AddRange(response.Voltages.Select(pair => MathNode.EquationOf(new MathNode.Function(TextFormatter.Format(new MathNode.Symbol("u", pair.Key)), new MathNode.Symbol("t")), Laplace.Time.TimeFolding.Of(pair.Value) ?? pair.Value.ToMathNode())));
        }

        // Wynik.
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "blocks.result", new RichTextBuilder().AddText("Odpowiedzi na pytania zadania.").Build(), results, kind: StepKind.Result));
        // Ostrzeżenia.
        string[] warnings = [.. parts.SelectMany(part => part.Solution.Warnings).Distinct()];
        // Sprawdzenia.
        string[] verified = [.. parts.SelectMany(part => part.Solution.VerifiedBy).Distinct()];
        // Rozwiązanie.
        return new Solution($"Obwód elektryczny: wyjście {TextFormatter.Format(Laplace.Equations.LinearOde.SymbolOf(CircuitEquation.UnknownOf(circuit.Output!)))}", "Obwód elektryczny", steps, MathNode.RowOf(results), warnings, verified);
    }

    // Wstęp teoretyczny: rozdziały §13 potrzebne w zadaniu i teoria Laplace’a użyta w odpowiedzi.
    private static SolutionStep Intro(CircuitTask task, CircuitResponse? response)
    {
        // Rozdziały.
        List<string> ids = ["elements"];
        // Równanie albo odpowiedź.
        if (task.Questions.HasFlag(CircuitQuestion.Equation) || response is not null)
        {
            // Równanie.
            ids.Add("equation");
        }

        // Transmitancja.
        if (task.Questions.HasFlag(CircuitQuestion.Transfer) || task.Questions.HasFlag(CircuitQuestion.StateSpace))
        {
            // Transmitancja.
            ids.Add("transfer");
        }

        // Odpowiedź.
        if (response is not null)
        {
            // Odpowiedź.
            ids.Add("response");
        }

        // Stan.
        if (task.Questions.HasFlag(CircuitQuestion.StateSpace))
        {
            // Stan.
            ids.Add("state");
        }

        // Opis.
        RichTextBuilder body = new();
        // Wzory.
        List<MathNode> formulas = [];
        // Każdy rozdział.
        foreach (TheorySection section in ids.Select(CircuitTheory.Section))
        {
            // Akapit.
            body.AddStrong(section.Title + ". ").AddText(section.Explanation + " ");
            // Wzory.
            formulas.AddRange(section.Formulas);
        }

        // Teoria Laplace’a użyta w odpowiedzi.
        if (response is not null)
        {
            // Wstęp z rozwiązania odpowiedzi.
            SolutionStep laplace = TheoryIntroBuilder.Intro(response.Solution, TheoryLevel.Formulas);
            // Opis.
            body.AddStrong("Transformata Laplace’a. ").AddText(laplace.Body.ToPlainText());
            // Wzory.
            formulas.AddRange(laplace.Formulas);
        }

        // Krok.
        return new SolutionStep(1, "Wstęp teoretyczny", TheoryIntroBuilder.RuleId, body.Build(), formulas, kind: StepKind.Theory);
    }

    // Dane zadania.
    private static SolutionStep Data(int number, CircuitTask task)
    {
        // Obwód.
        Circuit circuit = task.Circuit;
        // Pytania.
        string asked = string.Join(", ", new[]
        {
            // Równanie.
            task.Questions.HasFlag(CircuitQuestion.Equation) ? "równanie wejścia-wyjścia" : null,
            // Transmitancja.
            task.Questions.HasFlag(CircuitQuestion.Transfer) ? "transmitancja G(s)" : null,
            // Odpowiedź.
            task.Questions.HasFlag(CircuitQuestion.Response) ? "odpowiedź na wymuszenie i napięcia elementów" : null,
            // Stan.
            task.Questions.HasFlag(CircuitQuestion.StateSpace) ? "równania stanu i wyjścia" : null,
        }.OfType<string>());
        // Wzory danych.
        List<MathNode> given = [];
        // Wymuszenie.
        if (task.Forcing is { } forcing)
        {
            // e(t).
            given.Add(MathNode.EquationOf(new MathNode.Function(circuit.InputSource!.Name, new MathNode.Symbol("t")), forcing.ToMathNode()));
        }

        // Wartości liczbowe elementów.
        foreach (PassivePart part in circuit.Parts.OfType<PassivePart>().Where(part => part.Value != Symbol(part.Name)))
        {
            // R = 2.
            given.Add(MathNode.EquationOf(new MathNode.Text(part.Name), CircuitTransfer.Display(part.Value)));
        }

        // Warunki początkowe.
        foreach ((string name, RationalFunction value) in task.InitialValues)
        {
            // u_C(0) = …
            given.Add(MathNode.EquationOf(new MathNode.Text((circuit.Find(name) is InductorPart ? "i_" : "u_") + name + "(0)"), CircuitTransfer.Display(value)));
        }

        // Krok danych.
        // Bez zapisu tekstowego obwodu (ELE-021): wejście, wyjście i pytania.
        return SolutionBlocks.Data(number, $"Wejście: {circuit.InputSource!.Name}(t). Wyjście: {circuit.Output!.Label}. Szukamy: {asked}.", [.. given]);
    }

    // Symbol nazwy elementu (gdy nazwa jest poprawnym symbolem).
    private static RationalFunction? Symbol(string name) => Algebra.Symbol.TryCreate(name, out Algebra.Symbol? symbol, out _) ? RationalFunction.Of(symbol) : null;
}
