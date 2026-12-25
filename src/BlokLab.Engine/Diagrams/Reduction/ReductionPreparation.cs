// Przestrzeń nazw rozwiązań.
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Step 0 of a solution (docs/MATH.md §6, §8 point 1): the superposition principle (the other inputs are taken as zero)
/// and the choice of the output (the other outputs and everything that does not influence it are removed; an internal
/// output such as the error E is simply a signal in the middle of the diagram).
/// </summary>
// Przygotowanie schematu: superpozycja (jedno wejście) i wybór wyjścia; klasa statyczna.
internal static class ReductionPreparation
{
    // Zwraca stan startowy i kroki przygotowania.
    public static (ReductionState State, List<ReductionStep> Steps) Prepare(Diagram diagram, string input, string output)
    {
        // Stan startowy.
        ReductionState state = ReductionState.Start(diagram);
        // Kroki.
        List<ReductionStep> steps = [];
        // Kilka wejść…
        if (diagram.Elements.OfType<InputElement>().Count() > 1)
        {
            // …zostawiamy jedno…
            DiagramReduction reduction = diagram.WithOnlyInput(input);
            // …krok superpozycji.
            state = AddStep(state, reduction, steps, "superposition", "Zasada superpozycji", Superposition(state.Diagram, reduction, input));
        }

        // Kilka wyjść…
        if (state.Diagram.Elements.OfType<OutputElement>().Count() > 1)
        {
            // …zostawiamy jedno…
            DiagramReduction reduction = state.Diagram.WithOnlyOutput(output);
            // …krok wyboru wyjścia.
            state = AddStep(state, reduction, steps, "output-selection", "Wybór wyjścia", Selection(reduction, output));
        }

        // Wynik.
        return (state, steps);
    }

    // Opis superpozycji.
    private static RichTextBuilder Superposition(Diagram before, DiagramReduction reduction, string input)
    {
        // Tekst.
        RichTextBuilder text = new();
        // Wyzerowane wejścia.
        string[] zeros = [.. reduction.RemovedInputNames];
        // Przyjmujemy zera i opisujemy usunięte.
        text.AddStrong("Przyjmujemy " + string.Join(", ", zeros.Select(name => name + " = 0")) + " (zasada superpozycji)")
            .AddText(". Liczymy wpływ samego wejścia ").AddReference(before.FindByName(input)!.Id, input).AddText(": usuwamy ");
        // Usunięte elementy.
        text.AddText(Join(reduction.RemovedElements.Select(element => element.Name)));
        // Usunięte wejścia sumatorów…
        if (!reduction.RemovedSumInputs.IsEmpty)
        {
            // …dopisujemy.
            text.AddText(" oraz wejścia sumatorów: " + Join(reduction.RemovedSumInputs.Select(removed => $"{removed.SumName} (wejście {removed.InputNumber})")));
        }

        // Kropka.
        return text.AddText(".");
    }

    // Opis wyboru wyjścia.
    private static RichTextBuilder Selection(DiagramReduction reduction, string output)
    {
        // Tekst.
        RichTextBuilder text = new();
        // Wstęp.
        text.AddText("Liczymy transmitancję do wyjścia ").AddStrong(output).AddText(". Usuwamy elementy, które na nie nie wpływają");
        // Usunięte.
        string[] names = [.. reduction.RemovedElements.Select(element => element.Name)];
        // Lista albo kropka.
        return text.AddText(names.Length == 0 ? "." : ": " + Join(names) + ".");
    }

    // Nazwy po przecinku.
    private static string Join(IEnumerable<string> names) => string.Join(", ", names);

    // Dodaje krok przygotowania (gdy coś się zmieniło).
    private static ReductionState AddStep(ReductionState state, DiagramReduction reduction, List<ReductionStep> steps, string ruleId, string title, RichTextBuilder text)
    {
        // Bez zmian…
        if (reduction.IsUnchanged)
        {
            // …ten sam stan.
            return state;
        }

        // Nowy stan.
        ReductionState after = ReductionState.Start(reduction.Diagram);
        // Schemat przed.
        Diagram before = state.Diagram;
        // Usunięte.
        string[] removed = [.. reduction.RemovedElements.Select(element => element.Id)];
        // Zmienione sumatory.
        string[] changed = [.. reduction.RemovedSumInputs.Select(item => before.FindByName(item.SumName)?.Id).OfType<string>().Distinct(StringComparer.Ordinal).Except(removed, StringComparer.Ordinal)];
        // Krok.
        steps.Add(new ReductionStep(
            ruleId,
            title,
            [.. removed, .. changed],
            state,
            after,
            [],
            text.Build(),
            new SolutionStep.ElementHighlights([], removed, changed)));
        // Nowy stan.
        return after;
    }
}
