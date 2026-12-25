// Kolekcje niezmienne i biblioteka JSON.
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Serializes diagrams in the versioned BlokLab JSON format.</summary>
// Zapis i odczyt schematu w JSON (bez odbicia, generator źródeł); klasa statyczna.
public static class DiagramJson
{
    /// <summary>Writes a diagram as deterministic, indented JSON.</summary>
    // Zapisuje schemat do tekstu JSON.
    public static string Serialize(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Tekst JSON.
        return JsonSerializer.Serialize(ToDocument(diagram), DiagramJsonContext.Default.DiagramDocument);
    }

    // Schemat na obiekt pliku.
    internal static DiagramDocument ToDocument(Diagram diagram)
    {
        // Obiekt pliku: format, wersja, tytuł, elementy, przewody, wartości (posortowane), oczekiwania.
        DiagramDocument document = new()
        {
            Format = "bloklab-diagram",
            Version = 1,
            Title = diagram.Title,
            // Elementy.
            Elements = [.. diagram.Elements.Select(ToDto)],
            // Przewody.
            Wires = [.. diagram.Wires.Select(ToDto)],
            // Wartości posortowane po nazwie.
            Values = diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
            // Oczekiwane wyniki.
            Expectations = [.. diagram.Expectations.Select(item => new ExpectationDto { OutputName = item.OutputName, InputName = item.InputName, Expression = item.Expression, Mode = item.Mode.ToString() })],
        };
        // Obiekt.
        return document;
    }

    /// <summary>Reads a diagram, rejecting unsupported formats and versions with a Polish message.</summary>
    /// <remarks>A file with several document versions gives its first one (the task).</remarks>
    // Czyta schemat z tekstu JSON.
    public static Diagram Deserialize(string json) => FromDocument(ReadDocument(json));

    // Czyta i sprawdza obiekt pliku.
    internal static DiagramDocument ReadDocument(string json)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(json);
        // Obiekt pliku.
        DiagramDocument document;
        // Próbujemy…
        try
        {
            // …czytać (pusty plik: błąd).
            document = JsonSerializer.Deserialize(json, DiagramJsonContext.Default.DiagramDocument)
                ?? throw new FormatException("Plik schematu jest pusty. Wskaż plik JSON BlokLab.");
        }
        // Zły JSON…
        catch (JsonException exception)
        {
            // …błąd z komunikatem.
            throw new FormatException("Nie można odczytać pliku schematu. Sprawdź, czy zawiera poprawny JSON.", exception);
        }

        // Zły format…
        if (document.Format != "bloklab-diagram")
        {
            // …błąd.
            throw new FormatException("To nie jest plik schematu BlokLab (format musi mieć wartość „bloklab-diagram”).");
        }

        // Zła wersja…
        if (document.Version != 1)
        {
            // …błąd.
            throw new FormatException($"Wersja pliku schematu ({document.Version}) nie jest obsługiwana. Obsługiwana wersja: 1.");
        }

        // Obiekt.
        return document;
    }

    // Obiekt pliku na schemat.
    internal static Diagram FromDocument(DiagramDocument document)
    {
        // Próbujemy…
        try
        {
            // …zbudować i uporządkować rozgałęzienia.
            return Build(document).NormalizeBranches();
        }
        // Błąd schematu…
        catch (DiagramException exception)
        {
            // …błąd pliku.
            throw new FormatException($"Plik schematu jest uszkodzony: {exception.Message}", exception);
        }
        // Złe dane…
        catch (ArgumentException exception)
        {
            // …błąd pliku.
            throw new FormatException("Plik schematu zawiera niepoprawne dane. Zapisz schemat ponownie w BlokLab.", exception);
        }
    }

    // Buduje schemat z obiektu pliku.
    private static Diagram Build(DiagramDocument document)
    {
        // Pusty schemat z tytułem.
        Diagram result = Diagram.Empty.WithTitle(document.Title ?? "");
        // Dla każdego elementu…
        foreach (ElementDto item in NotNull(document.Elements))
        {
            // …element zależny od rodzaju…
            Element element = item.Kind switch
            {
                // …wejście…
                "input" => new InputElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y)),
                // …wyjście…
                "output" => new OutputElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y)),
                // …blok…
                "block" => new BlockElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y), item.Value, ParseEnum<Orientation>(item.Orientation),
                    item.Size is null ? BlockSize.Normal : ParseEnum<BlockSize>(item.Size)),
                // …sumator…
                "sum" => new SumElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y),
                    [.. NotNull(item.Inputs).Select(input => new SumInput(ParseEnum<Sign>(input.Sign), ParseEnum<Side>(input.Side)))], ParseEnum<Orientation>(item.Orientation)),
                // …rozgałęzienie…
                "branch" => new BranchElement(Required(item.Id), Required(item.Name), new GridPoint(item.X, item.Y)),
                // …nieznany: błąd.
                _ => throw new FormatException($"Nieznany rodzaj elementu schematu: „{item.Kind}”."),
            };
            // …dodajemy.
            result = result.AddElement(element);
        }

        // Dla każdego przewodu…
        foreach (WireDto item in NotNull(document.Wires))
        {
            // …dodajemy.
            result = result.WithWire(new Wire(Required(item.Id),
                new PortRef(Required(item.FromElementId), ParseEnum<PortDirection>(item.FromDirection), item.FromIndex),
                new PortRef(Required(item.ToElementId), ParseEnum<PortDirection>(item.ToDirection), item.ToIndex),
                [.. NotNull(item.Waypoints).Select(point => new GridPoint(point.X, point.Y))], item.Label));
        }

        // Dla każdej wartości…
        foreach ((string name, string value) in document.Values ?? [])
        {
            // …dodajemy.
            result = result.WithValue(name, value);
        }

        // Oczekiwane wyniki.
        return result.WithExpectations(NotNull(document.Expectations).Select(item =>
            new DiagramExpectation(Required(item.OutputName), Required(item.InputName), Required(item.Expression),
                item.Mode is null ? DiagramExpectationMode.Symbolic : ParseEnum<DiagramExpectationMode>(item.Mode))));
    }

    // Element na obiekt pliku.
    private static ElementDto ToDto(Element element)
    {
        // Wspólne pola.
        ElementDto dto = new() { Id = element.Id, Name = element.Name, X = element.Position.X, Y = element.Position.Y };
        // Pola zależne od rodzaju.
        switch (element)
        {
            // Wejście.
            case InputElement:
                // Rodzaj.
                dto.Kind = "input";
                // Koniec.
                break;
            // Wyjście.
            case OutputElement:
                // Rodzaj.
                dto.Kind = "output";
                // Koniec.
                break;
            // Blok.
            case BlockElement block:
                // Rodzaj.
                dto.Kind = "block";
                // Wartość.
                dto.Value = block.Value;
                // Obrót.
                dto.Orientation = block.Orientation.ToString();
                // Rozmiar (zwykły pomijamy).
                dto.Size = block.Size == BlockSize.Normal ? null : block.Size.ToString();
                // Koniec.
                break;
            // Sumator.
            case SumElement sum:
                // Rodzaj.
                dto.Kind = "sum";
                // Obrót.
                dto.Orientation = sum.Orientation.ToString();
                // Wejścia.
                dto.Inputs = [.. sum.Inputs.Select(input => new SumInputDto { Sign = input.Sign.ToString(), Side = input.Side.ToString() })];
                // Koniec.
                break;
            // Rozgałęzienie.
            case BranchElement:
                // Rodzaj.
                dto.Kind = "branch";
                // Koniec.
                break;
            // Inny…
            default:
                // …błąd.
                throw new FormatException($"Nieobsługiwany rodzaj elementu: {element.GetType().Name}.");
        }

        // Obiekt.
        return dto;
    }

    // Przewód na obiekt pliku: id, porty, punkty, podpis.
    private static WireDto ToDto(Wire wire) => new()
    {
        Id = wire.Id,
        FromElementId = wire.From.ElementId,
        // Kierunek portu źródła.
        FromDirection = wire.From.Direction.ToString(),
        // Numer portu źródła.
        FromIndex = wire.From.Index,
        // Element celu.
        ToElementId = wire.To.ElementId,
        // Kierunek portu celu.
        ToDirection = wire.To.Direction.ToString(),
        // Numer portu celu.
        ToIndex = wire.To.Index,
        // Punkty załamania.
        Waypoints = [.. wire.Waypoints.Select(point => new PointDto { X = point.X, Y = point.Y })],
        // Podpis.
        Label = wire.Label,
    };

    // Wartość wyliczenia z tekstu albo błąd.
    private static T ParseEnum<T>(string? value) where T : struct, Enum =>
        Enum.TryParse(value, ignoreCase: false, out T parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new FormatException($"Nieznana wartość „{value}” w pliku schematu.");

    // The DTO lists are declared without nulls, but a damaged file can still contain them.
    private static List<T> NotNull<T>(List<T>? items) where T : class =>
        items is null ? []
        : items.Any(item => item is null) ? throw new FormatException("Plik schematu zawiera pustą pozycję (null) na liście. Zapisz schemat ponownie w BlokLab.")
        : items;

    // Wymagany tekst albo błąd.
    private static string Required(string? value) => value ?? throw new FormatException("W pliku schematu brakuje wymaganej wartości.");
}

// Obiekt pliku schematu (dla serializacji JSON).
internal sealed class DiagramDocument
{
    // Format.
    public string? Format { get; set; }
    // Wersja.
    public int Version { get; set; }
    // Tytuł.
    public string? Title { get; set; }
    // Elementy.
    public List<ElementDto>? Elements { get; set; }
    // Przewody.
    public List<WireDto>? Wires { get; set; }
    // Wartości parametrów.
    public Dictionary<string, string>? Values { get; set; }
    // Oczekiwane wyniki.
    public List<ExpectationDto>? Expectations { get; set; }

    // Optional (docs: versions of a document); the fields above describe the first version, the task.
    public List<VersionDto>? Versions { get; set; }
    // Numer aktywnej wersji.
    public int? ActiveVersion { get; set; }
}

// Wersja w pliku.
internal sealed class VersionDto
{
    // Nazwa.
    public string? Name { get; set; }
    // Schemat.
    public DiagramDocument? Diagram { get; set; }
}

// Element w pliku.
internal sealed class ElementDto
{
    // Rodzaj.
    public string? Kind { get; set; }
    // Id.
    public string? Id { get; set; }
    // Nazwa.
    public string? Name { get; set; }
    // Kolumna.
    public int X { get; set; }
    // Wiersz.
    public int Y { get; set; }
    // Wartość.
    public string? Value { get; set; }
    // Obrót.
    public string? Orientation { get; set; }
    // Rozmiar.
    public string? Size { get; set; }
    // Wejścia sumatora.
    public List<SumInputDto>? Inputs { get; set; }
}

// Wejście sumatora w pliku.
internal sealed class SumInputDto
{
    // Znak.
    public string? Sign { get; set; }
    // Strona.
    public string? Side { get; set; }
}

// Przewód w pliku.
internal sealed class WireDto
{
    // Id.
    public string? Id { get; set; }
    // Element źródła.
    public string? FromElementId { get; set; }
    // Kierunek portu źródła.
    public string? FromDirection { get; set; }
    // Numer portu źródła.
    public int FromIndex { get; set; }
    // Element celu.
    public string? ToElementId { get; set; }
    // Kierunek portu celu.
    public string? ToDirection { get; set; }
    // Numer portu celu.
    public int ToIndex { get; set; }
    // Punkty załamania.
    public List<PointDto>? Waypoints { get; set; }
    // Podpis.
    public string? Label { get; set; }
}

// Punkt w pliku.
internal sealed class PointDto
{
    // Kolumna.
    public int X { get; set; }
    // Wiersz.
    public int Y { get; set; }
}

// Oczekiwany wynik w pliku.
internal sealed class ExpectationDto
{
    // Wyjście.
    public string? OutputName { get; set; }
    // Wejście.
    public string? InputName { get; set; }
    // Wzór.
    public string? Expression { get; set; }
    // Sposób porównania.
    public string? Mode { get; set; }
}

// Atrybuty: ustawienia JSON i typ dla generatora źródeł.
[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DiagramDocument))]
internal partial class DiagramJsonContext : JsonSerializerContext;
