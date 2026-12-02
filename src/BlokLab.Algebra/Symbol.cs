using System.Diagnostics.CodeAnalysis;

namespace BlokLab.Algebra;

/// <summary>
/// A variable name such as <c>G1</c>, <c>H12</c>, <c>K</c>, <c>K_p</c>, <c>ω_n</c>, <c>G_z1</c> or <c>s</c> (docs/DSL.md §3):
/// one Latin or Greek letter, optional digits, optionally <c>_</c> and a subscript of letters and digits.
/// Equal when the names are equal. Ordering for display: <see cref="SymbolOrder"/>.
/// </summary>
public sealed record Symbol
{
    private const int MaxNumberDigits = 9;

    /// <summary>Creates a symbol; the name must be valid (see <see cref="TryCreate"/>).</summary>
    /// <exception cref="ArgumentException">The name is not valid; the message (Polish) says how to fix it.</exception>
    public Symbol(string name)
    {
        if (!TryParse(name, out char letter, out int? number, out string? subscript, out string? error))
        {
            throw new ArgumentException(error, nameof(name));
        }

        Name = name;
        Letter = letter;
        Number = number;
        Subscript = subscript;
    }

    /// <summary>The Laplace variable <c>s</c>.</summary>
    public static Symbol S { get; } = new("s");

    /// <summary>The whole name, e.g. <c>K_p</c>.</summary>
    public string Name { get; }

    /// <summary>The leading letter, e.g. <c>K</c> in <c>K_p</c>.</summary>
    public char Letter { get; }

    /// <summary>The number after the letter, e.g. 12 in <c>H12</c>; null when there are no digits.</summary>
    public int? Number { get; }

    /// <summary>The subscript after <c>_</c>, e.g. <c>p</c> in <c>K_p</c>; null when there is none.</summary>
    public string? Subscript { get; }

    /// <summary>Creates a symbol, or explains in Polish why the name is not valid.</summary>
    public static bool TryCreate(
        string? name,
        [NotNullWhen(true)] out Symbol? symbol,
        [NotNullWhen(false)] out string? error)
    {
        if (TryParse(name, out _, out _, out _, out error))
        {
            symbol = new Symbol(name);
            return true;
        }

        symbol = null;
        return false;
    }

    /// <summary>The name.</summary>
    public override string ToString() => Name;

    private static bool TryParse(
        [NotNullWhen(true)] string? name,
        out char letter,
        out int? number,
        out string? subscript,
        [NotNullWhen(false)] out string? error)
    {
        letter = default;
        number = null;
        subscript = null;

        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Nazwa nie może być pusta. Wpisz literę, np. G1 albo K_p.";
            return false;
        }

        if (!IsLetter(name[0]))
        {
            error = $"Nazwa „{name}” musi zaczynać się literą (łacińską albo grecką), np. G1 albo K_p.";
            return false;
        }

        letter = name[0];
        int position = 1;
        while (position < name.Length && char.IsAsciiDigit(name[position]))
        {
            position++;
        }

        int digits = position - 1;
        if (digits > MaxNumberDigits)
        {
            error = $"Numer w nazwie „{name}” jest za długi (najwyżej {MaxNumberDigits} cyfr).";
            return false;
        }

        if (digits > 0)
        {
            number = int.Parse(name.AsSpan(1, digits), System.Globalization.CultureInfo.InvariantCulture);
        }

        if (position == name.Length)
        {
            error = null;
            return true;
        }

        char next = name[position];
        if (next != '_')
        {
            error = IsLetter(next)
                ? $"Nazwa „{name}” jest niepoprawna: po literze mogą stać tylko cyfry. Indeks oddziel podkreśleniem, np. {name[..position]}_{name[position..]}."
                : $"Nazwa „{name}” zawiera niedozwolony znak „{next}”. Dozwolone są litery, cyfry i „_” przed indeksem.";
            return false;
        }

        string rest = name[(position + 1)..];
        if (rest.Length == 0)
        {
            error = $"Po znaku „_” w nazwie „{name}” musi stać indeks z liter lub cyfr, np. {name}p.";
            return false;
        }

        foreach (char c in rest)
        {
            if (!IsLetter(c) && !char.IsAsciiDigit(c))
            {
                error = $"Indeks w nazwie „{name}” może zawierać tylko litery i cyfry (niedozwolony znak „{c}”).";
                return false;
            }
        }

        subscript = rest;
        error = null;
        return true;
    }

    /// <summary>Latin (ASCII) or Greek letter.</summary>
    internal static bool IsLetter(char c) => char.IsAsciiLetter(c) || IsGreekLetter(c);

    /// <summary>Greek capital Α–Ω or small α–ω.</summary>
    internal static bool IsGreekLetter(char c) =>
        c is (>= 'Α' and <= 'Ω' and not '΢') or (>= 'α' and <= 'ω');
}
