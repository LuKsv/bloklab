// Biblioteka z atrybutami dla analizy null.
using System.Diagnostics.CodeAnalysis;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// A variable name such as <c>G1</c>, <c>H12</c>, <c>K</c>, <c>K_p</c>, <c>ω_n</c>, <c>G_z1</c> or <c>s</c> (docs/DSL.md §3):
/// one Latin or Greek letter, optional digits, optionally <c>_</c> and a subscript of letters and digits.
/// Equal when the names are equal. Ordering for display: <see cref="SymbolOrder"/>.
/// </summary>
// Symbol (nazwa zmiennej), np. G1, K_p, ω_n albo s; rekord, więc równość porównuje wartości.
public sealed record Symbol
{
    // Najwięcej cyfr w numerze po literze.
    private const int MaxNumberDigits = 9;

    /// <summary>Creates a symbol; the name must be valid (see <see cref="TryCreate"/>).</summary>
    /// <exception cref="ArgumentException">The name is not valid; the message (Polish) says how to fix it.</exception>
    // Konstruktor: nazwa musi być poprawna.
    public Symbol(string name)
    {
        // Rozbieramy nazwę na części; gdy się nie da…
        if (!TryParse(name, out char letter, out int? number, out string? subscript, out string? error))
        {
            // …zgłaszamy błąd z polskim komunikatem.
            throw new ArgumentException(error, nameof(name));
        }

        // Zapisujemy całą nazwę.
        Name = name;
        // Literę.
        Letter = letter;
        // Numer (może go nie być).
        Number = number;
        // Indeks po podkreśleniu (może go nie być).
        Subscript = subscript;
    }

    /// <summary>The Laplace variable <c>s</c>.</summary>
    // Zmienna Laplace’a s.
    public static Symbol S { get; } = new("s");

    /// <summary>The whole name, e.g. <c>K_p</c>.</summary>
    // Cała nazwa, np. K_p.
    public string Name { get; }

    /// <summary>The leading letter, e.g. <c>K</c> in <c>K_p</c>.</summary>
    // Litera na początku.
    public char Letter { get; }

    /// <summary>The number after the letter, e.g. 12 in <c>H12</c>; null when there are no digits.</summary>
    // Numer po literze, np. 12 w H12 (null, gdy brak cyfr).
    public int? Number { get; }

    /// <summary>The subscript after <c>_</c>, e.g. <c>p</c> in <c>K_p</c>; null when there is none.</summary>
    // Indeks po „_”, np. p w K_p (null, gdy brak).
    public string? Subscript { get; }

    /// <summary>Creates a symbol, or explains in Polish why the name is not valid.</summary>
    // Tworzy symbol albo zwraca polski opis, dlaczego nazwa jest zła (bez wyjątku).
    public static bool TryCreate(
        string? name,
        [NotNullWhen(true)] out Symbol? symbol,
        [NotNullWhen(false)] out string? error)
    {
        // Nazwa poprawna…
        if (TryParse(name, out _, out _, out _, out error))
        {
            // …tworzymy symbol.
            symbol = new Symbol(name);
            // Udało się.
            return true;
        }

        // Brak symbolu.
        symbol = null;
        // Nie udało się (błąd jest w error).
        return false;
    }

    /// <summary>The name.</summary>
    // Tekst symbolu to jego nazwa.
    public override string ToString() => Name;

    // Rozbiór nazwy na literę, numer i indeks; przy błędzie podaje komunikat.
    private static bool TryParse(
        [NotNullWhen(true)] string? name,
        out char letter,
        out int? number,
        out string? subscript,
        [NotNullWhen(false)] out string? error)
    {
        // Wartość domyślna litery.
        letter = default;
        // Brak numeru.
        number = null;
        // Brak indeksu.
        subscript = null;

        // Pusta nazwa…
        if (string.IsNullOrWhiteSpace(name))
        {
            // …komunikat, co wpisać.
            error = "Nazwa nie może być pusta. Wpisz literę, np. G1 albo K_p.";
            // Błąd.
            return false;
        }

        // Pierwszy znak musi być literą…
        if (!IsLetter(name[0]))
        {
            // …inaczej komunikat.
            error = $"Nazwa „{name}” musi zaczynać się literą (łacińską albo grecką), np. G1 albo K_p.";
            // Błąd.
            return false;
        }

        // Zapamiętujemy literę.
        letter = name[0];
        // Czytamy dalej od drugiego znaku.
        int position = 1;
        // Przechodzimy po kolejnych cyfrach.
        while (position < name.Length && char.IsAsciiDigit(name[position]))
        {
            // Następny znak.
            position++;
        }

        // Liczba cyfr numeru.
        int digits = position - 1;
        // Za długi numer…
        if (digits > MaxNumberDigits)
        {
            // …komunikat z limitem.
            error = $"Numer w nazwie „{name}” jest za długi (najwyżej {MaxNumberDigits} cyfr).";
            // Błąd.
            return false;
        }

        // Są cyfry…
        if (digits > 0)
        {
            // …zamieniamy je na liczbę.
            number = int.Parse(name.AsSpan(1, digits), System.Globalization.CultureInfo.InvariantCulture);
        }

        // Nazwa się skończyła…
        if (position == name.Length)
        {
            // …bez błędu…
            error = null;
            // …udało się.
            return true;
        }

        // Następny znak po cyfrach.
        char next = name[position];
        // Musi to być podkreślenie…
        if (next != '_')
        {
            // …inaczej komunikat: litera po cyfrach (podpowiadamy podkreślenie) albo niedozwolony znak.
            error = IsLetter(next)
                ? $"Nazwa „{name}” jest niepoprawna: po literze mogą stać tylko cyfry. Indeks oddziel podkreśleniem, np. {name[..position]}_{name[position..]}."
                : $"Nazwa „{name}” zawiera niedozwolony znak „{next}”. Dozwolone są litery, cyfry i „_” przed indeksem.";
            // Błąd.
            return false;
        }

        // Indeks: wszystko po podkreśleniu.
        string rest = name[(position + 1)..];
        // Pusty indeks…
        if (rest.Length == 0)
        {
            // …komunikat.
            error = $"Po znaku „_” w nazwie „{name}” musi stać indeks z liter lub cyfr, np. {name}p.";
            // Błąd.
            return false;
        }

        // Sprawdzamy każdy znak indeksu.
        foreach (char c in rest)
        {
            // Dozwolone są litery i cyfry…
            if (!IsLetter(c) && !char.IsAsciiDigit(c))
            {
                // …inaczej komunikat.
                error = $"Indeks w nazwie „{name}” może zawierać tylko litery i cyfry (niedozwolony znak „{c}”).";
                // Błąd.
                return false;
            }
        }

        // Zapisujemy indeks.
        subscript = rest;
        // Bez błędu.
        error = null;
        // Udało się.
        return true;
    }

    /// <summary>Latin (ASCII) or Greek letter.</summary>
    // Litera łacińska (ASCII) albo grecka.
    internal static bool IsLetter(char c) => char.IsAsciiLetter(c) || IsGreekLetter(c);

    /// <summary>Greek capital Α–Ω or small α–ω.</summary>
    // Grecka wielka Α–Ω (bez nieużywanego znaku ΢) albo mała α–ω.
    internal static bool IsGreekLetter(char c) =>
        c is (>= 'Α' and <= 'Ω' and not '΢') or (>= 'α' and <= 'ω');
}
