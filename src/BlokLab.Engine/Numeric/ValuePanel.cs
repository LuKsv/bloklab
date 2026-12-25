// Biblioteki: symbole i schemat.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// Model of the value panel: every symbol that wants a value (blocks and parameters used in values), the text
/// typed for it, whether the text is valid, and which symbols stay symbols in the result (docs/MATH.md §11).
/// </summary>
// Panel wartości: bloki i parametry z wpisanymi wartościami.
public sealed class ValuePanel
{
    // Konstruktor prywatny z listą wpisów.
    private ValuePanel(IReadOnlyList<ValueEntry> entries) => Entries = entries;

    /// <summary>Rows sorted blocks first, then parameters, each group by name.</summary>
    // Wszystkie wpisy.
    public IReadOnlyList<ValueEntry> Entries { get; }

    /// <summary>Symbols that will stay in the result because they have no valid value.</summary>
    // Wpisy bez wartości (zostają literami).
    public IReadOnlyList<ValueEntry> Remaining => [.. Entries.Where(entry => entry.StaysSymbolic)];

    /// <summary>The row of the symbol, or null.</summary>
    // Wpis o danej nazwie.
    public ValueEntry? Find(string name) => Entries.FirstOrDefault(entry => entry.Name == name);

    /// <summary>Builds the panel of a diagram.</summary>
    // Buduje panel ze schematu.
    public static ValuePanel Of(Diagram diagram)
    {
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Teksty wartości według nazwy.
        Dictionary<string, string> texts = new(StringComparer.Ordinal);
        // Nazwy bloków.
        HashSet<string> blocks = new(StringComparer.Ordinal);
        // Dla każdego bloku.
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>())
        {
            // Zapamiętujemy nazwę.
            blocks.Add(block.Name);
            // Blok z wartością.
            if (block.Value is not null)
            {
                // Zapamiętujemy tekst.
                texts[block.Name] = block.Value;
            }
        }

        // Wartości parametrów ze schematu.
        foreach ((string name, string text) in diagram.Values)
        {
            // Zapamiętujemy tekst (nadpisuje wartość bloku).
            texts[name] = text;
        }

        // Wszystkie nazwy, na start bloki.
        HashSet<string> names = new(blocks, StringComparer.Ordinal);
        // Dodajemy nazwy z wartościami.
        foreach (string name in texts.Keys)
        {
            // Dodajemy nazwę.
            names.Add(name);
        }

        // Dodajemy litery użyte w wartościach.
        foreach (string text in texts.Values)
        {
            // Dla każdej litery.
            foreach (Symbol symbol in ParseOrEmpty(text))
            {
                // Dodajemy.
                names.Add(symbol.Name);
            }
        }

        // Wpisy panelu.
        List<ValueEntry> entries = [];
        // Najpierw bloki, potem parametry, alfabetycznie.
        foreach (string name in names.OrderBy(n => blocks.Contains(n) ? 0 : 1).ThenBy(n => n, StringComparer.Ordinal))
        {
            // Tekst wartości (pusty, gdy brak).
            string text = texts.GetValueOrDefault(name, string.Empty);
            // Wpis z rodzajem i błędem walidacji.
            entries.Add(new ValueEntry(name, blocks.Contains(name) ? ValueKind.Block : ValueKind.Parameter, text, Validate(diagram, name, text)));
        }

        // Gotowy panel.
        return new ValuePanel(entries);
    }

    /// <summary>
    /// The diagram with the value of <paramref name="name"/> set to <paramref name="text"/>; empty text removes the value.
    /// Blocks keep their value on the block, a parameter (or a block already valued as a parameter) in the parameter list.
    /// </summary>
    // Ustawia wartość bloku albo parametru i zwraca nowy schemat.
    public static Diagram SetText(Diagram diagram, string name, string text)
    {
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Nazwa musi być podana.
        ArgumentNullException.ThrowIfNull(name);
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Tekst bez spacji z brzegów.
        string trimmed = text.Trim();
        // Pusty tekst usuwa wartość.
        string? value = trimmed.Length == 0 ? null : trimmed;
        // Czy to nazwa bloku.
        bool isBlock = diagram.Elements.OfType<BlockElement>().Any(block => block.Name == name);
        // Parametr albo blok z wartością w słowniku: zmieniamy słownik.
        if (!isBlock || diagram.Values.ContainsKey(name))
        {
            // Usuwamy albo ustawiamy wartość.
            return value is null ? diagram.WithoutValue(name) : diagram.WithValue(name, value);
        }

        // Blok: zmieniamy jego wartość.
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Name == name))
        {
            // Nowy schemat z blokiem o nowej wartości.
            diagram = diagram.ReplaceElement(block with { Value = value });
        }

        // Zwracamy schemat.
        return diagram;
    }

    // Sprawdza wartość; zwraca komunikat błędu albo brak.
    private static string? Validate(Diagram diagram, string name, string text)
    {
        // Pusta wartość jest poprawna.
        if (string.IsNullOrWhiteSpace(text))
        {
            // Bez błędu.
            return null;
        }

        // Parsowanie może się nie udać.
        try
        {
            // Parsujemy wartość.
            RationalFunction value = BlockValues.Parse(text);
            // Wartość nie może zależeć od samej siebie.
            if (value.Variables.Contains(new Symbol(name)))
            {
                // Komunikat o odwołaniu do siebie.
                return $"Wartość „{name}” odwołuje się do samej siebie. Wpisz liczbę albo wyrażenie bez „{name}”.";
            }

            // Blok o tej nazwie.
            BlockElement? block = diagram.Elements.OfType<BlockElement>().FirstOrDefault(b => b.Name == name);
            // Gdy to blok, sprawdzamy jego wartość w schemacie.
            if (block is not null)
            {
                // Rozwiązanie wartości bloku.
                _ = BlockValues.Resolve(block with { Value = text }, diagram);
            }

            // Bez błędu.
            return null;
        }
        // Błędny zapis.
        catch (FormatException exception)
        {
            // Komunikat parsera.
            return exception.Message;
        }
        // Dzielenie przez zero.
        catch (DivideByZeroException)
        {
            // Komunikat o dzieleniu przez zero.
            return "Wartość zawiera dzielenie przez zero.";
        }
    }

    // Litery w wartości (pusto, gdy wartość jest błędna).
    private static IEnumerable<Symbol> ParseOrEmpty(string text)
    {
        // Parsowanie może się nie udać.
        try
        {
            // Litery poza s.
            return BlockValues.Parse(text).Variables.Where(symbol => symbol != Symbol.S);
        }
        // Błędna wartość.
        catch (Exception exception) when (exception is FormatException or DivideByZeroException)
        {
            // Brak liter.
            return [];
        }
    }
}
