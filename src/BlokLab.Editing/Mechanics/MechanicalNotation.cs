// Biblioteki: kolekcje i formatowanie.
using System.Globalization;

// Przestrzeń nazw rysunku układu mechanicznego.
namespace BlokLab.Editing.Mechanics;

/// <summary>
/// Changes of the text notation of a mechanical system made from the window (MEC-013): adding a mass, a spring or a damper
/// between points, changing the value of a part, removing a part and setting the input or the outputs. Only the lines
/// concerned change; comments, values and the other lines stay as the student wrote them.
/// </summary>
// Zmiany zapisu tekstowego układu mechanicznego (dodanie, wartość, usunięcie, wejście, wyjście).
public static class MechanicalNotation
{
    /// <summary>The letter of a mass.</summary>
    // Litera masy.
    public const char Mass = 'm';

    /// <summary>The letter of a spring.</summary>
    // Litera sprężyny.
    public const char Spring = 'k';

    /// <summary>The letter of a damper.</summary>
    // Litera tłumika.
    public const char Damper = 'b';

    /// <summary>The names of the parts in the notation, in its order.</summary>
    // Nazwy elementów zapisu w kolejności.
    public static IReadOnlyList<string> PartNames(string text)
    {
        // Linie.
        List<string> lines = Lines(text);
        // Pierwsze słowa linii elementów.
        return [.. PartLines(lines).Select(index => Tokens(lines[index])[0])];
    }

    /// <summary>The points of the parts in the notation (with the wall 0 first), without repeats.</summary>
    // Punkty elementów zapisu (najpierw ściana 0).
    public static IReadOnlyList<string> Points(string text)
    {
        // Linie.
        List<string> lines = Lines(text);
        // Ściana i punkty elementów.
        return [.. new[] { "0" }.Concat(PartLines(lines).SelectMany(index => PointsOf(Tokens(lines[index])))).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>The first free name of a part of the kind (k1, k2, …).</summary>
    // Pierwsza wolna nazwa elementu danego rodzaju.
    public static string FreeName(string text, char kind)
    {
        // Zajęte nazwy.
        HashSet<string> taken = new(PartNames(text), StringComparer.Ordinal);
        // Pierwszy wolny numer.
        int number = 1;
        // Szukamy.
        while (taken.Contains(kind.ToString() + number.ToString(CultureInfo.InvariantCulture)))
        {
            // Następny.
            number++;
        }

        // Nazwa.
        return kind.ToString() + number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Adds a part (a mass at <paramref name="first"/>, or a spring or damper between the points) after the last part; the new name in <paramref name="name"/>.</summary>
    // Dodaje element po ostatnim elemencie zapisu.
    public static string AddPart(string text, char kind, string first, string? second, string? value, out string name)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Punkt musi być podany.
        ArgumentException.ThrowIfNullOrWhiteSpace(first);
        // Masa ma jeden punkt, inne dwa.
        if (kind != Mass && string.IsNullOrWhiteSpace(second))
        {
            // Błąd wywołania.
            throw new ArgumentException("A spring or a damper needs two points.", nameof(second));
        }

        // Nowa nazwa.
        name = FreeName(text, kind);
        // Linie.
        List<string> lines = Lines(text);
        // Linia elementu.
        string line = LineOf(name, kind == Mass ? [first.Trim()] : [first.Trim(), second!.Trim()], value);
        // Miejsce: po ostatnim elemencie albo na początku.
        int at = PartLines(lines).DefaultIfEmpty(-1).Max() + 1;
        // Wstawiamy.
        lines.Insert(at, line);
        // Tekst.
        return Join(lines);
    }

    /// <summary>Sets the value of the part (empty: the symbol of its name); the text unchanged when there is no such part.</summary>
    // Zmienia wartość elementu.
    public static string SetValue(string text, string name, string? value)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Linie.
        List<string> lines = Lines(text);
        // Linia elementu.
        int index = IndexOf(lines, name);
        // Brak elementu.
        if (index < 0)
        {
            // Bez zmian.
            return text;
        }

        // Nowa linia z tymi samymi punktami.
        lines[index] = LineOf(name, PointsOf(Tokens(lines[index])), value);
        // Osobne przypisania wartości tego elementu znikają.
        lines.RemoveAll(line => IsAssignmentOf(line, name));
        // Tekst.
        return Join(lines);
    }

    /// <summary>The value written on the line of the part (empty when it has none or there is no such part).</summary>
    // Wartość zapisana w linii elementu.
    public static string ValueOf(string text, string name)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Linie.
        List<string> lines = Lines(text);
        // Linia elementu.
        int index = IndexOf(lines, name);
        // Brak elementu.
        if (index < 0)
        {
            // Pusto.
            return string.Empty;
        }

        // Słowa linii.
        string[] tokens = Tokens(lines[index]);
        // Słowa po nazwie i punktach.
        return string.Join(' ', tokens.Skip(1 + PointsOf(tokens).Length));
    }

    /// <summary>Removes the part and its own value line; the text unchanged when there is no such part.</summary>
    // Usuwa element.
    public static string Remove(string text, string name)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Linie.
        List<string> lines = Lines(text);
        // Linia elementu.
        int index = IndexOf(lines, name);
        // Brak elementu.
        if (index < 0)
        {
            // Bez zmian.
            return text;
        }

        // Usuwamy linię.
        lines.RemoveAt(index);
        // I przypisanie wartości.
        lines.RemoveAll(line => IsAssignmentOf(line, name));
        // Tekst.
        return Join(lines);
    }

    /// <summary>Sets the line „wejście: …” (replaced, or added after the parts).</summary>
    // Ustawia wejście.
    public static string SetInput(string text, string notation) => SetKeyLine(text, "wejście", notation);

    /// <summary>Sets the line „wyjście: …” (replaced, or added after the input).</summary>
    // Ustawia wyjście.
    public static string SetOutput(string text, string notation) => SetKeyLine(text, "wyjście", notation);

    // Ustawia linię „klucz: wartość”.
    private static string SetKeyLine(string text, string key, string notation)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Zapis musi być podany.
        ArgumentException.ThrowIfNullOrWhiteSpace(notation);
        // Linie.
        List<string> lines = Lines(text);
        // Nowa linia.
        string line = key + ": " + notation.Trim();
        // Istniejąca linia.
        int index = lines.FindIndex(item => KeyOf(item) == key);
        // Zastępujemy.
        if (index >= 0)
        {
            // Nowa treść.
            lines[index] = line;
        }
        // Dodajemy.
        else
        {
            // Po elementach, przypisaniach i wejściu (przed wymuszeniem, pytaniami i resztą).
            int at = lines.FindLastIndex(item => Tokens(item) is { Length: > 0 } tokens && (IsPart(item) || KeyOf(item) == "wejście" || (tokens.Length >= 3 && tokens[1] == "=" && !tokens[0].Contains('(', StringComparison.Ordinal)))) + 1;
            // Wstawiamy.
            lines.Insert(at, line);
        }

        // Tekst.
        return Join(lines);
    }

    // Linia elementu: nazwa, punkty i wartość.
    private static string LineOf(string name, IEnumerable<string> points, string? value) =>
        // Nazwa, punkty i wartość (gdy podana).
        string.Join(' ', new[] { name }.Concat(points).Concat(string.IsNullOrWhiteSpace(value) ? [] : [value.Trim()]));

    // Numer linii elementu albo −1.
    private static int IndexOf(List<string> lines, string name) => PartLines(lines).Where(index => Tokens(lines[index])[0] == name).DefaultIfEmpty(-1).First();

    // Numery linii elementów.
    private static IEnumerable<int> PartLines(List<string> lines) => Enumerable.Range(0, lines.Count).Where(index => IsPart(lines[index]));

    // Czy linia opisuje element (m p, k p q, b p q, z wartością albo bez).
    private static bool IsPart(string line)
    {
        // Treść bez komentarza.
        string body = Body(line);
        // Bez dwukropka i przypisania.
        if (body.Contains(':', StringComparison.Ordinal) || body.Contains('=', StringComparison.Ordinal))
        {
            // To nie element.
            return false;
        }

        // Słowa.
        string[] tokens = Tokens(line);
        // Nazwa zaczyna się od m, k albo b.
        return tokens.Length >= 2 && tokens[0][0] is Mass or Spring or Damper;
    }

    // Punkty elementu: jeden dla masy, dwa dla innych.
    private static string[] PointsOf(string[] tokens) => tokens[0][0] == Mass ? tokens[1..2] : tokens[1..Math.Min(3, tokens.Length)];

    // Czy linia przypisuje wartość elementowi („k1 = 3”).
    private static bool IsAssignmentOf(string line, string name) => Tokens(line) is { Length: >= 3 } tokens && tokens[0] == name && tokens[1] == "=";

    // Klucz linii „klucz: …” bez polskich znaków w porównaniu.
    private static string? KeyOf(string line)
    {
        // Treść.
        string body = Body(line).Trim();
        // Dwukropek.
        int colon = body.IndexOf(':', StringComparison.Ordinal);
        // Brak.
        if (colon <= 0)
        {
            // Brak klucza.
            return null;
        }

        // Klucz małymi literami.
        string key = body[..colon].Trim().ToLowerInvariant();
        // Wejście bez ogonków.
        return key switch
        {
            // Wejście.
            "wejście" or "wejscie" => "wejście",
            // Wyjście.
            "wyjście" or "wyjscie" => "wyjście",
            // Inny klucz.
            _ => key,
        };
    }

    // Słowa treści (przypisanie „=” jako osobne słowo).
    private static string[] Tokens(string line) => Body(line).Replace("=", " = ", StringComparison.Ordinal).Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);

    // Treść linii bez komentarza.
    private static string Body(string line)
    {
        // Komentarz #.
        int hash = line.IndexOf('#', StringComparison.Ordinal);
        // Komentarz //.
        int slashes = line.IndexOf("//", StringComparison.Ordinal);
        // Pierwszy początek komentarza.
        int cut = new[] { hash, slashes }.Where(index => index >= 0).DefaultIfEmpty(line.Length).Min();
        // Treść.
        return line[..cut];
    }

    // Linie tekstu bez pustej końcówki.
    private static List<string> Lines(string text)
    {
        // Linie.
        List<string> lines = [.. text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')];
        // Bez pustej ostatniej linii.
        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            // Usuwamy.
            lines.RemoveAt(lines.Count - 1);
        }

        // Linie.
        return lines;
    }

    // Tekst z linii (każda zakończona znakiem nowej linii systemu Windows).
    private static string Join(List<string> lines) => string.Concat(lines.Select(line => line + "\r\n"));
}
