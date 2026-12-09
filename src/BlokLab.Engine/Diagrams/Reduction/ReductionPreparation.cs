using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Step 0 of a solution (docs/MATH.md §6, §8 point 1): the superposition principle (the other inputs are taken as zero)
/// and the choice of the output (the other outputs and everything that does not influence it are removed; an internal
/// output such as the error E is simply a signal in the middle of the diagram).
/// </summary>
internal static class ReductionPreparation
{
    public static (ReductionState State, List<ReductionStep> Steps) Prepare(Diagram diagram, string input, string output)
    {
        ReductionState state = ReductionState.Start(diagram);
        List<ReductionStep> steps = [];
        if (diagram.Elements.OfType<InputElement>().Count() > 1)
        {
            DiagramReduction reduction = diagram.WithOnlyInput(input);
            state = AddStep(state, reduction, steps, "superposition", "Zasada superpozycji", Superposition(state.Diagram, reduction, input));
        }

        if (state.Diagram.Elements.OfType<OutputElement>().Count() > 1)
        {
            DiagramReduction reduction = state.Diagram.WithOnlyOutput(output);
            state = AddStep(state, reduction, steps, "output-selection", "Wybór wyjścia", Selection(reduction, output));
        }

        return (state, steps);
    }

    private static RichTextBuilder Superposition(Diagram before, DiagramReduction reduction, string input)
    {
        RichTextBuilder text = new();
        string[] zeros = [.. reduction.RemovedInputNames];
        text.AddStrong("Przyjmujemy " + string.Join(", ", zeros.Select(name => name + " = 0")) + " (zasada superpozycji)")
            .AddText(". Liczymy wpływ samego wejścia ").AddReference(before.FindByName(input)!.Id, input).AddText(": usuwamy ");
        text.AddText(Join(reduction.RemovedElements.Select(element => element.Name)));
        if (!reduction.RemovedSumInputs.IsEmpty)
        {
            text.AddText(" oraz wejścia sumatorów: " + Join(reduction.RemovedSumInputs.Select(removed => $"{removed.SumName} (wejście {removed.InputNumber})")));
        }

        return text.AddText(".");
    }

    private static RichTextBuilder Selection(DiagramReduction reduction, string output)
    {
        RichTextBuilder text = new();
        text.AddText("Liczymy transmitancję do wyjścia ").AddStrong(output).AddText(". Usuwamy elementy, które na nie nie wpływają");
        string[] names = [.. reduction.RemovedElements.Select(element => element.Name)];
        return text.AddText(names.Length == 0 ? "." : ": " + Join(names) + ".");
    }

    private static string Join(IEnumerable<string> names) => string.Join(", ", names);

    private static ReductionState AddStep(ReductionState state, DiagramReduction reduction, List<ReductionStep> steps, string ruleId, string title, RichTextBuilder text)
    {
        if (reduction.IsUnchanged)
        {
            return state;
        }

        ReductionState after = ReductionState.Start(reduction.Diagram);
        Diagram before = state.Diagram;
        string[] removed = [.. reduction.RemovedElements.Select(element => element.Id)];
        string[] changed = [.. reduction.RemovedSumInputs.Select(item => before.FindByName(item.SumName)?.Id).OfType<string>().Distinct(StringComparer.Ordinal).Except(removed, StringComparer.Ordinal)];
        steps.Add(new ReductionStep(
            ruleId,
            title,
            [.. removed, .. changed],
            state,
            after,
            [],
            text.Build(),
            new SolutionStep.ElementHighlights([], removed, changed)));
        return after;
    }
}
