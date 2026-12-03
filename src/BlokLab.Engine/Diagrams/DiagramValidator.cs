using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

namespace BlokLab.Engine.Diagrams;

/// <summary>Checks diagram structure, element names and block expressions before solving.</summary>
public static class DiagramValidator
{
    /// <summary>Returns all detected issues in a stable order.</summary>
    public static ImmutableArray<Issue> Validate(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ImmutableArray<Issue>.Builder issues = ImmutableArray.CreateBuilder<Issue>();

        if (!diagram.Elements.Any(element => element is InputElement))
        {
            Add(issues, "diagram.input.missing", IssueSeverity.Error, [], "Dodaj wejście, np. U, do schematu.");
        }

        if (!diagram.Elements.Any(element => element is OutputElement))
        {
            Add(issues, "diagram.output.missing", IssueSeverity.Error, [], "Dodaj wyjście, np. Y, do schematu.");
        }

        Dictionary<string, string> firstElementByName = new(StringComparer.Ordinal);
        foreach (Element element in diagram.Elements)
        {
            ValidateName(element, firstElementByName, issues);
            ValidateElement(element, diagram, issues);
        }

        return issues.ToImmutable();
    }

    private static void ValidateName(Element element, Dictionary<string, string> firstElementByName, ImmutableArray<Issue>.Builder issues)
    {
        if (!Symbol.TryCreate(element.Name, out _, out string? error) || element.Name == "s")
        {
            string message = element.Name == "s"
                ? "Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Zmień nazwę elementu."
                : error!;
            Add(issues, "element.name.invalid", IssueSeverity.Error, [element.Id], message);
        }

        if (string.IsNullOrEmpty(element.Name))
        {
            return;
        }

        if (firstElementByName.TryGetValue(element.Name, out string? firstId))
        {
            Add(issues, "element.name.duplicate", IssueSeverity.Error, [firstId, element.Id],
                $"Nazwa „{element.Name}” jest użyta więcej niż raz. Zmień nazwę jednego z elementów.");
        }
        else
        {
            firstElementByName.Add(element.Name, element.Id);
        }
    }

    private static void ValidateElement(Element element, Diagram diagram, ImmutableArray<Issue>.Builder issues)
    {
        if (element is SumElement { Inputs.IsEmpty: true } sum)
        {
            Add(issues, "sum.inputs.missing", IssueSeverity.Error, [sum.Id],
                $"Sumator {sum.Name} nie ma wejść. Dodaj wejście i połącz je z sygnałem.");
        }

        foreach (ElementPort port in element.Ports())
        {
            if (port.Reference.Direction == PortDirection.Input && diagram.IncomingWire(port.Reference) is null)
            {
                string message = element switch
                {
                    BlockElement block => $"Blok {block.Name} nie ma wejścia: połącz go z sygnałem.",
                    SumElement junction => $"Sumator {junction.Name} nie ma podłączonego wejścia {port.Reference.Index + 1}: połącz je z sygnałem.",
                    BranchElement branch => $"Rozgałęzienie {branch.Name} nie ma wejścia: połącz je z sygnałem.",
                    OutputElement output => $"Wyjście {output.Name} nie ma sygnału: połącz je z elementem.",
                    _ => $"Element {element.Name} nie ma podłączonego wejścia: połącz je z sygnałem.",
                };
                Add(issues, "element.input.unconnected", IssueSeverity.Error, [element.Id], message);
            }
        }

        if (element is BlockElement { Value: not null } blockWithValue)
        {
            ParseResult parsed = ExprParser.Parse(blockWithValue.Value);
            foreach (ParseError error in parsed.Errors)
            {
                Add(issues, "block.value.invalid", IssueSeverity.Error, [blockWithValue.Id],
                    $"Wartość bloku {blockWithValue.Name} ma błąd przy znaku {error.Position + 1}: {error.Message}");
            }
        }

        if (element is BlockElement blockElement && diagram.OutgoingWires(PortRef.Out(blockElement.Id)).IsEmpty)
        {
            Add(issues, "block.output.unused", IssueSeverity.Warning, [blockElement.Id],
                $"Blok {blockElement.Name} nie ma wyjścia: połącz go z kolejnym elementem.");
        }

        if (element is BranchElement branchElement && diagram.OutgoingWires(PortRef.Out(branchElement.Id)).IsEmpty)
        {
            Add(issues, "branch.output.unused", IssueSeverity.Error, [branchElement.Id],
                $"Rozgałęzienie {branchElement.Name} nie ma wyjścia: połącz je z kolejnym elementem.");
        }
    }

    private static void Add(
        ImmutableArray<Issue>.Builder issues,
        string code,
        IssueSeverity severity,
        ImmutableArray<string> elementIds,
        string message) =>
        issues.Add(new Issue(code, severity, elementIds, message));
}
