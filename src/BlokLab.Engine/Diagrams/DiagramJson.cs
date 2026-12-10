using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlokLab.Engine.Diagrams;

/// <summary>Serializes diagrams in the versioned BlokLab JSON format.</summary>
public static class DiagramJson
{
    /// <summary>Writes a diagram as deterministic, indented JSON.</summary>
    public static string Serialize(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return JsonSerializer.Serialize(ToDocument(diagram), DiagramJsonContext.Default.DiagramDocument);
    }

    internal static DiagramDocument ToDocument(Diagram diagram)
    {
        DiagramDocument document = new()
        {
            Format = "bloklab-diagram",
            Version = 1,
            Title = diagram.Title,
            Elements = [.. diagram.Elements.Select(ToDto)],
            Wires = [.. diagram.Wires.Select(ToDto)],
            Values = diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
            Expectations = [.. diagram.Expectations.Select(item => new ExpectationDto { OutputName = item.OutputName, InputName = item.InputName, Expression = item.Expression, Mode = item.Mode.ToString() })],
        };
        return document;
    }

    /// <summary>Reads a diagram, rejecting unsupported formats and versions with a Polish message.</summary>
    /// <remarks>A file with several document versions gives its first one (the task).</remarks>
    public static Diagram Deserialize(string json) => FromDocument(ReadDocument(json));

    internal static DiagramDocument ReadDocument(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        DiagramDocument document;
        try
        {
            document = JsonSerializer.Deserialize(json, DiagramJsonContext.Default.DiagramDocument)
                ?? throw new FormatException("Plik schematu jest pusty. Wskaż plik JSON BlokLab.");
        }
        catch (JsonException exception)
        {
            throw new FormatException("Nie można odczytać pliku schematu. Sprawdź, czy zawiera poprawny JSON.", exception);
        }

        if (document.Format != "bloklab-diagram")
        {
            throw new FormatException("To nie jest plik schematu BlokLab (format musi mieć wartość „bloklab-diagram”).");
        }

        if (document.Version != 1)
        {
            throw new FormatException($"Wersja pliku schematu ({document.Version}) nie jest obsługiwana. Obsługiwana wersja: 1.");
        }

        return document;
    }

    internal static Diagram FromDocument(DiagramDocument document)
    {
        try
        {
            return Build(document).NormalizeBranches();
        }
        catch (DiagramException exception)
        {
            throw new FormatException($"Plik schematu jest uszkodzony: {exception.Message}", exception);
        }
        catch (ArgumentException exception)
        {
            throw new FormatException("Plik schematu zawiera niepoprawne dane. Zapisz schemat ponownie w BlokLab.", exception);
        }
    }

    private static Diagram Build(DiagramDocument document)
    {
        Diagram result = Diagram.Empty.WithTitle(document.Title ?? "");
        foreach (ElementDto item in NotNull(document.Elements))
        {
            Element element = item.Kind switch
            {
                "input" => new InputElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y)),
                "output" => new OutputElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y)),
                "block" => new BlockElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y), item.Value, ParseEnum<Orientation>(item.Orientation),
                    item.Size is null ? BlockSize.Normal : ParseEnum<BlockSize>(item.Size)),
                "sum" => new SumElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y),
                    [.. NotNull(item.Inputs).Select(input => new SumInput(ParseEnum<Sign>(input.Sign), ParseEnum<Side>(input.Side)))], ParseEnum<Orientation>(item.Orientation)),
                "branch" => new BranchElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y)),
                _ => throw new FormatException($"Nieznany rodzaj elementu schematu: „{item.Kind}”."),
            };
            result = result.AddElement(element);
        }

        foreach (WireDto item in NotNull(document.Wires))
        {
            result = result.WithWire(new Wire(Required(item.Id),
                new PortRef(Required(item.FromElementId), ParseEnum<PortDirection>(item.FromDirection), item.FromIndex),
                new PortRef(Required(item.ToElementId), ParseEnum<PortDirection>(item.ToDirection), item.ToIndex),
                [.. NotNull(item.Waypoints).Select(point => new GridPoint(point.X, point.Y))], item.Label));
        }

        foreach ((string name, string value) in document.Values ?? [])
        {
            result = result.WithValue(name, value);
        }

        return result.WithExpectations(NotNull(document.Expectations).Select(item =>
            new DiagramExpectation(Required(item.OutputName), Required(item.InputName), Required(item.Expression),
                item.Mode is null ? DiagramExpectationMode.Symbolic : ParseEnum<DiagramExpectationMode>(item.Mode))));
    }

    private static ElementDto ToDto(Element element)
    {
        ElementDto dto = new() { Id = element.Id, Name = element.Name, X = element.Position.X, Y = element.Position.Y };
        switch (element)
        {
            case InputElement:
                dto.Kind = "input";
                break;
            case OutputElement:
                dto.Kind = "output";
                break;
            case BlockElement block:
                dto.Kind = "block";
                dto.Value = block.Value;
                dto.Orientation = block.Orientation.ToString();
                dto.Size = block.Size == BlockSize.Normal ? null : block.Size.ToString();
                break;
            case SumElement sum:
                dto.Kind = "sum";
                dto.Orientation = sum.Orientation.ToString();
                dto.Inputs = [.. sum.Inputs.Select(input => new SumInputDto { Sign = input.Sign.ToString(), Side = input.Side.ToString() })];
                break;
            case BranchElement:
                dto.Kind = "branch";
                break;
            default:
                throw new FormatException($"Nieobsługiwany rodzaj elementu: {element.GetType().Name}.");
        }

        return dto;
    }

    private static WireDto ToDto(Wire wire) => new()
    {
        Id = wire.Id,
        FromElementId = wire.From.ElementId,
        FromDirection = wire.From.Direction.ToString(),
        FromIndex = wire.From.Index,
        ToElementId = wire.To.ElementId,
        ToDirection = wire.To.Direction.ToString(),
        ToIndex = wire.To.Index,
        Waypoints = [.. wire.Waypoints.Select(point => new PointDto { X = point.X, Y = point.Y })],
        Label = wire.Label,
    };

    private static T ParseEnum<T>(string? value) where T : struct, Enum =>
        Enum.TryParse(value, ignoreCase: false, out T parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new FormatException($"Nieznana wartość „{value}” w pliku schematu.");

    // The DTO lists are declared without nulls, but a damaged file can still contain them.
    private static List<T> NotNull<T>(List<T>? items) where T : class =>
        items is null ? []
        : items.Any(item => item is null) ? throw new FormatException("Plik schematu zawiera pustą pozycję (null) na liście. Zapisz schemat ponownie w BlokLab.")
        : items;

    private static string Required(string? value) => value ?? throw new FormatException("W pliku schematu brakuje wymaganej wartości.");
}

internal sealed class DiagramDocument
{
    public string? Format { get; set; }
    public int Version { get; set; }
    public string? Title { get; set; }
    public List<ElementDto>? Elements { get; set; }
    public List<WireDto>? Wires { get; set; }
    public Dictionary<string, string>? Values { get; set; }
    public List<ExpectationDto>? Expectations { get; set; }

    // Optional (docs: versions of a document); the fields above describe the first version, the task.
    public List<VersionDto>? Versions { get; set; }
    public int? ActiveVersion { get; set; }
}

internal sealed class VersionDto
{
    public string? Name { get; set; }
    public DiagramDocument? Diagram { get; set; }
}

internal sealed class ElementDto
{
    public string? Kind { get; set; }
    public string? Id { get; set; }
    public string? Name { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public string? Value { get; set; }
    public string? Orientation { get; set; }
    public string? Size { get; set; }
    public List<SumInputDto>? Inputs { get; set; }
}

internal sealed class SumInputDto
{
    public string? Sign { get; set; }
    public string? Side { get; set; }
}

internal sealed class WireDto
{
    public string? Id { get; set; }
    public string? FromElementId { get; set; }
    public string? FromDirection { get; set; }
    public int FromIndex { get; set; }
    public string? ToElementId { get; set; }
    public string? ToDirection { get; set; }
    public int ToIndex { get; set; }
    public List<PointDto>? Waypoints { get; set; }
    public string? Label { get; set; }
}

internal sealed class PointDto
{
    public int X { get; set; }
    public int Y { get; set; }
}

internal sealed class ExpectationDto
{
    public string? OutputName { get; set; }
    public string? InputName { get; set; }
    public string? Expression { get; set; }
    public string? Mode { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DiagramDocument))]
internal partial class DiagramJsonContext : JsonSerializerContext;
