// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>An element of a passive circuit seen as a one-port: a resistor, an inductor, a capacitor, or a series or parallel connection of such elements.</summary>
// Element obwodu: klasa bazowa dla R, L, C i połączeń (dziedziczenie, polimorfizm).
public abstract record CircuitElement
{
    /// <summary>The operator impedance <c>Z(s)</c> of the one-port.</summary>
    // Impedancja elementu (każda klasa liczy ją po swojemu).
    public abstract RationalFunction Impedance { get; }

    /// <summary>The text of the connection, for example <c>R1 + (L1 ‖ C1)</c>.</summary>
    // Opis elementu jako tekst.
    public abstract string Describe();

    /// <summary>The admittance <c>Y(s) = 1/Z(s)</c>.</summary>
    /// <exception cref="ArgumentException">The impedance is zero (a short circuit has no admittance).</exception>
    // Admitancja 1/Z (zwarcie to błąd).
    public RationalFunction Admittance =>
        Impedance.IsZero ? throw new ArgumentException($"Ramię „{Describe()}” jest zwarciem (impedancja równa zero), więc nie ma admitancji.") : RationalFunction.One / Impedance;

    /// <summary>All elements connected in series, left to right.</summary>
    // Połączenie szeregowe kilku elementów.
    public static CircuitElement SeriesOf(params CircuitElement[] elements)
    {
        // Lista musi być podana.
        ArgumentNullException.ThrowIfNull(elements);
        // Co najmniej jeden element; łączymy parami.
        return elements.Length == 0 ? throw new ArgumentException("Połączenie szeregowe potrzebuje co najmniej jednego elementu.", nameof(elements)) : elements.Aggregate((left, right) => new SeriesConnection(left, right));
    }

    /// <summary>All elements connected in parallel, left to right.</summary>
    // Połączenie równoległe kilku elementów.
    public static CircuitElement ParallelOf(params CircuitElement[] elements)
    {
        // Lista musi być podana.
        ArgumentNullException.ThrowIfNull(elements);
        // Co najmniej jeden element; łączymy parami.
        return elements.Length == 0 ? throw new ArgumentException("Połączenie równoległe potrzebuje co najmniej jednego elementu.", nameof(elements)) : elements.Aggregate((left, right) => new ParallelConnection(left, right));
    }

    /// <summary>The symbol of an element name, or a Polish message when the name is not a valid symbol.</summary>
    // Symbol z nazwy elementu.
    protected static Symbol NameSymbol(string name)
    {
        // Nazwa musi być podana.
        ArgumentNullException.ThrowIfNull(name);
        // Poprawna nazwa albo błąd.
        return Symbol.TryCreate(name, out Symbol? symbol, out string? error) ? symbol : throw new ArgumentException($"Nazwa elementu „{name}” jest niepoprawna: {error}", nameof(name));
    }

    /// <summary>The value of an element: the given one, or the symbol of its name when no number was given.</summary>
    // Wartość elementu: podana albo symbol nazwy (zero to błąd).
    protected static RationalFunction ValueOf(string name, RationalFunction? value)
    {
        // Wartość albo symbol.
        RationalFunction resolved = value ?? RationalFunction.Of(NameSymbol(name));
        // Zero to błąd z podpowiedzią.
        return resolved.IsZero ? throw new ArgumentException($"Element „{name}” ma wartość zero. Wpisz liczbę większą od zera albo zostaw sam symbol.", nameof(value)) : resolved;
    }
}
