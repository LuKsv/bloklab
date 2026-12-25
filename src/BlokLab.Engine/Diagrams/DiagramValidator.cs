// Kolekcje niezmienne; potem przestrzenie nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Checks diagram structure, element names and block expressions before solving.</summary>
// Sprawdzanie schematu: lista problemów z komunikatami; klasa statyczna.
public static class DiagramValidator
{
    /// <summary>Returns all detected issues in a stable order.</summary>
    // Sprawdza schemat.
    public static ImmutableArray<Issue> Validate(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Lista problemów.
        ImmutableArray<Issue>.Builder issues = ImmutableArray.CreateBuilder<Issue>();

        // Brak wejścia…
        if (!diagram.Elements.Any(element => element is InputElement))
        {
            // …błąd.
            Add(issues, "diagram.input.missing", IssueSeverity.Error, [], "Dodaj wejście, np. U, do schematu.");
        }

        // Brak wyjścia…
        if (!diagram.Elements.Any(element => element is OutputElement))
        {
            // …błąd.
            Add(issues, "diagram.output.missing", IssueSeverity.Error, [], "Dodaj wyjście, np. Y, do schematu.");
        }

        // Pierwszy element z daną nazwą.
        Dictionary<string, string> firstElementByName = new(StringComparer.Ordinal);
        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …nazwa…
            ValidateName(element, firstElementByName, issues);
            // …połączenia i wartość.
            ValidateElement(element, diagram, issues);
        }

        // Problemy.
        return issues.ToImmutable();
    }

    // Sprawdza nazwę elementu.
    private static void ValidateName(Element element, Dictionary<string, string> firstElementByName, ImmutableArray<Issue>.Builder issues)
    {
        // Zła nazwa albo zarezerwowane „s”…
        if (!Symbol.TryCreate(element.Name, out _, out string? error) || element.Name == "s")
        {
            // …komunikat…
            string message = element.Name == "s"
                ? "Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Zmień nazwę elementu."
                : error!;
            // …błąd.
            Add(issues, "element.name.invalid", IssueSeverity.Error, [element.Id], message);
        }

        // Pusta nazwa…
        if (string.IsNullOrEmpty(element.Name))
        {
            // …koniec.
            return;
        }

        // Nazwa już użyta…
        if (firstElementByName.TryGetValue(element.Name, out string? firstId))
        {
            // …błąd z oboma elementami.
            Add(issues, "element.name.duplicate", IssueSeverity.Error, [firstId, element.Id],
                $"Nazwa „{element.Name}” jest użyta więcej niż raz. Zmień nazwę jednego z elementów.");
        }
        // Inaczej…
        else
        {
            // …zapamiętujemy.
            firstElementByName.Add(element.Name, element.Id);
        }
    }

    // Sprawdza połączenia i wartość elementu.
    private static void ValidateElement(Element element, Diagram diagram, ImmutableArray<Issue>.Builder issues)
    {
        // Sumator bez wejść…
        if (element is SumElement { Inputs.IsEmpty: true } sum)
        {
            // …błąd.
            Add(issues, "sum.inputs.missing", IssueSeverity.Error, [sum.Id],
                $"Sumator {sum.Name} nie ma wejść. Dodaj wejście i połącz je z sygnałem.");
        }

        // Dla każdego portu…
        foreach (ElementPort port in element.Ports())
        {
            // …wejście bez przewodu…
            if (port.Reference.Direction == PortDirection.Input && diagram.IncomingWire(port.Reference) is null)
            {
                // …komunikat zależny od rodzaju elementu…
                string message = element switch
                {
                    // …blok…
                    BlockElement block => $"Blok {block.Name} nie ma wejścia: połącz go z sygnałem.",
                    // …sumator…
                    SumElement junction => $"Sumator {junction.Name} nie ma podłączonego wejścia {port.Reference.Index + 1}: połącz je z sygnałem.",
                    // …rozgałęzienie…
                    BranchElement branch => $"Rozgałęzienie {branch.Name} nie ma wejścia: połącz je z sygnałem.",
                    // …wyjście…
                    OutputElement output => $"Wyjście {output.Name} nie ma sygnału: połącz je z elementem.",
                    // …inny…
                    _ => $"Element {element.Name} nie ma podłączonego wejścia: połącz je z sygnałem.",
                };
                // …błąd.
                Add(issues, "element.input.unconnected", IssueSeverity.Error, [element.Id], message);
            }
        }

        // Blok z wartością…
        if (element is BlockElement { Value: not null } blockWithValue)
        {
            // …czytamy wzór…
            ParseResult parsed = ExprParser.Parse(blockWithValue.Value);
            // …dla każdego błędu składni…
            foreach (ParseError error in parsed.Errors)
            {
                // …błąd z miejscem.
                Add(issues, "block.value.invalid", IssueSeverity.Error, [blockWithValue.Id],
                    $"Wartość bloku {blockWithValue.Name} ma błąd przy znaku {error.Position + 1}: {error.Message}");
            }
        }

        // Blok bez wyjścia…
        if (element is BlockElement blockElement && diagram.OutgoingWires(PortRef.Out(blockElement.Id)).IsEmpty)
        {
            // …ostrzeżenie.
            Add(issues, "block.output.unused", IssueSeverity.Warning, [blockElement.Id],
                $"Blok {blockElement.Name} nie ma wyjścia: połącz go z kolejnym elementem.");
        }

        // Rozgałęzienie bez wyjścia…
        if (element is BranchElement branchElement && diagram.OutgoingWires(PortRef.Out(branchElement.Id)).IsEmpty)
        {
            // …błąd.
            Add(issues, "branch.output.unused", IssueSeverity.Error, [branchElement.Id],
                $"Rozgałęzienie {branchElement.Name} nie ma wyjścia: połącz je z kolejnym elementem.");
        }
    }

    // Dodaje problem do listy.
    private static void Add(
        ImmutableArray<Issue>.Builder issues,
        string code,
        IssueSeverity severity,
        ImmutableArray<string> elementIds,
        string message) =>
        issues.Add(new Issue(code, severity, elementIds, message));
}
