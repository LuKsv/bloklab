// Biblioteki: kod diagnostyczny, wyrażenia regularne, algebra i wartości bloków.
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw modelu obwodu.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// Reads the value of a part as the student writes it (ELE-012): a number with or without the unit of the part (10 Ω, 4,7 kΩ,
/// 10 mH, 100 µF), a fraction, a decimal or an expression with symbols (R, 2*R, u0). The result is exact.
/// </summary>
// Odczyt wartości elementu z jednostką i przedrostkiem.
public static partial class PartValueText
{
    /// <summary>The unit of the part: Ω, H or F (empty for sources).</summary>
    // Jednostka elementu.
    public static string UnitOf(CircuitPart part) => part switch
    {
        // Rezystor.
        ResistorPart => "Ω",
        // Cewka.
        InductorPart => "H",
        // Kondensator.
        CapacitorPart => "F",
        // Źródła bez jednostki wartości.
        _ => string.Empty,
    };

    /// <summary>Reads the value for the part; false with a message in Polish when the text is wrong.</summary>
    // Odczytuje wartość; przy błędzie polski komunikat.
    public static bool TryParse(string text, CircuitPart part, [NotNullWhen(true)] out RationalFunction? value, [NotNullWhen(false)] out string? error)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(text);
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Bez odstępów na brzegach.
        string trimmed = text.Trim();
        // Jednostka elementu.
        string unit = UnitOf(part);
        // Pusty tekst.
        if (trimmed.Length == 0)
        {
            // Brak wartości.
            value = null;
            // Komunikat.
            error = $"Wpisz wartość elementu {part.Name}, np. {Example(part)}.";
            // Porażka.
            return false;
        }

        // Liczba z przedrostkiem i jednostką.
        Match match = NumberPattern().Match(trimmed);
        // Pasuje.
        if (match.Success)
        {
            // Podana jednostka.
            string written = match.Groups[3].Value;
            // Zła jednostka.
            if (written.Length > 0 && !IsUnit(written, unit))
            {
                // Brak wartości.
                value = null;
                // Komunikat.
                error = unit.Length == 0
                    // Źródło.
                    ? $"Element {part.Name} nie ma wartości z jednostką."
                    // Element bierny.
                    : $"Jednostką elementu {part.Name} jest {unit}, a nie „{written}”. Wpisz np. {Example(part)}.";
                // Porażka.
                return false;
            }

            // Liczba z kropką.
            RationalFunction number = BlockValues.Parse(match.Groups[1].Value.Replace(',', '.').Replace(" ", string.Empty, StringComparison.Ordinal));
            // Mnożnik przedrostka.
            value = number * Factor(match.Groups[2].Value);
            // Sprawdzenie znaku (przy błędzie bez wartości).
            return Check(part, ref value, out error);
        }

        // Wyrażenie z symbolami.
        try
        {
            // Wartość.
            value = BlockValues.Parse(trimmed);
        }
        // Zły tekst.
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException)
        {
            // Brak wartości.
            value = null;
            // Komunikat.
            error = $"Nie rozumiem wartości „{trimmed}”. Wpisz liczbę z jednostką (np. {Example(part)}) albo symbol (np. {part.Name}).";
            // Porażka.
            return false;
        }

        // Sprawdzenie znaku (przy błędzie bez wartości).
        return Check(part, ref value, out error);
    }

    // Wartość dodatnia (dla liczb) i niezerowa.
    private static bool Check(CircuitPart part, [NotNullWhen(true)] ref RationalFunction? value, [NotNullWhen(false)] out string? error)
    {
        // Wartość do sprawdzenia.
        RationalFunction checkedValue = value!;
        // Przy błędzie bez wartości.
        value = null;
        // Zero.
        if (checkedValue.IsZero)
        {
            // Komunikat.
            error = $"Wartość elementu {part.Name} nie może być równa zero.";
            // Porażka.
            return false;
        }

        // Stała ujemna.
        if (checkedValue.Numerator.IsConstant && checkedValue.Denominator.IsConstant && checkedValue.Numerator.Evaluate(new Dictionary<Symbol, BigRational>()).Sign * checkedValue.Denominator.Evaluate(new Dictionary<Symbol, BigRational>()).Sign < 0)
        {
            // Komunikat.
            error = $"Wartość elementu {part.Name} musi być dodatnia.";
            // Porażka.
            return false;
        }

        // Dobrze: wartość wraca.
        value = checkedValue;
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Czy napis to jednostka elementu.
    private static bool IsUnit(string written, string unit) => unit switch
    {
        // Om: Ω, ohm, om.
        "Ω" => written is "Ω" or "ohm" or "Ohm" or "om" or "Om",
        // Henr i farad: wielka litera.
        "H" or "F" => written == unit,
        // Źródła: żadna jednostka.
        _ => false,
    };

    // Mnożnik przedrostka.
    private static RationalFunction Factor(string prefix) => prefix switch
    {
        // Piko.
        "p" => BlockValues.Parse("1/1000000000000"),
        // Nano.
        "n" => BlockValues.Parse("1/1000000000"),
        // Mikro.
        "u" or "µ" or "μ" => BlockValues.Parse("1/1000000"),
        // Mili.
        "m" => BlockValues.Parse("1/1000"),
        // Kilo.
        "k" => 1000,
        // Mega.
        "M" => 1000000,
        // Bez przedrostka.
        _ => 1,
    };

    // Przykład wartości elementu.
    private static string Example(CircuitPart part) => part switch
    {
        // Rezystor.
        ResistorPart => "10 Ω albo 4,7 kΩ",
        // Cewka.
        InductorPart => "10 mH",
        // Kondensator.
        CapacitorPart => "100 µF",
        // Źródło.
        _ => "1",
    };

    /// <summary>The units offered for <paramref name="part"/> in the value window, the base unit first (Ω, kΩ, MΩ; H, mH, µH; F, mF, µF, nF, pF).</summary>
    // Jednostki do wyboru dla elementu (pierwsza: podstawowa).
    public static IReadOnlyList<string> UnitsOf(CircuitPart part) => part switch
    {
        // Rezystor.
        ResistorPart => ["Ω", "kΩ", "MΩ"],
        // Cewka.
        InductorPart => ["H", "mH", "µH"],
        // Kondensator.
        CapacitorPart => ["F", "mF", "µF", "nF", "pF"],
        // Inne bez jednostki.
        _ => [],
    };

    /// <summary>
    /// The text with the chosen unit: a bare number („4,7”) gets <paramref name="unit"/> („4,7 kΩ”); a text with its own unit,
    /// a symbol or an empty text stays as it is.
    /// </summary>
    // Doklejenie wybranej jednostki do samej liczby.
    public static string WithUnit(string text, string unit)
    {
        // Tekst i jednostka nie mogą być null.
        ArgumentNullException.ThrowIfNull(text);
        // Jednostka.
        ArgumentNullException.ThrowIfNull(unit);
        // Bez spacji na brzegach.
        string trimmed = text.Trim();
        // Sama liczba i jest jednostka: doklejamy, inaczej bez zmian.
        return unit.Length > 0 && BareNumber().IsMatch(trimmed) ? $"{trimmed} {unit}" : trimmed;
    }

    // Sama liczba: 10, 4,7, 1/2.
    [GeneratedRegex(@"^[0-9]+(?:[.,][0-9]+)?(?:\s*/\s*[0-9]+)?$")]
    private static partial Regex BareNumber();

    // Liczba (z ułamkiem albo przecinkiem), przedrostek, jednostka.
    [GeneratedRegex(@"^([0-9]+(?:[.,][0-9]+)?(?:\s*/\s*[0-9]+)?)\s*([pnuµμmkM]?)\s*(Ω|ohm|Ohm|om|Om|H|F|[A-Za-z]+)?$")]
    private static partial Regex NumberPattern();
}
