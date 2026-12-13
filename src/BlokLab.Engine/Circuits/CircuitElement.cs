using BlokLab.Algebra;

namespace BlokLab.Engine.Circuits;

/// <summary>An element of a passive circuit seen as a one-port: a resistor, an inductor, a capacitor, or a series or parallel connection of such elements.</summary>
public abstract record CircuitElement
{
    /// <summary>The operator impedance <c>Z(s)</c> of the one-port.</summary>
    public abstract RationalFunction Impedance { get; }

    /// <summary>The text of the connection, for example <c>R1 + (L1 ‖ C1)</c>.</summary>
    public abstract string Describe();

    /// <summary>The admittance <c>Y(s) = 1/Z(s)</c>.</summary>
    /// <exception cref="ArgumentException">The impedance is zero (a short circuit has no admittance).</exception>
    public RationalFunction Admittance =>
        Impedance.IsZero ? throw new ArgumentException($"Ramię „{Describe()}” jest zwarciem (impedancja równa zero), więc nie ma admitancji.") : RationalFunction.One / Impedance;

    /// <summary>All elements connected in series, left to right.</summary>
    public static CircuitElement SeriesOf(params CircuitElement[] elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        return elements.Length == 0 ? throw new ArgumentException("Połączenie szeregowe potrzebuje co najmniej jednego elementu.", nameof(elements)) : elements.Aggregate((left, right) => new SeriesConnection(left, right));
    }

    /// <summary>All elements connected in parallel, left to right.</summary>
    public static CircuitElement ParallelOf(params CircuitElement[] elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        return elements.Length == 0 ? throw new ArgumentException("Połączenie równoległe potrzebuje co najmniej jednego elementu.", nameof(elements)) : elements.Aggregate((left, right) => new ParallelConnection(left, right));
    }

    /// <summary>The symbol of an element name, or a Polish message when the name is not a valid symbol.</summary>
    protected static Symbol NameSymbol(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Symbol.TryCreate(name, out Symbol? symbol, out string? error) ? symbol : throw new ArgumentException($"Nazwa elementu „{name}” jest niepoprawna: {error}", nameof(name));
    }

    /// <summary>The value of an element: the given one, or the symbol of its name when no number was given.</summary>
    protected static RationalFunction ValueOf(string name, RationalFunction? value)
    {
        RationalFunction resolved = value ?? RationalFunction.Of(NameSymbol(name));
        return resolved.IsZero ? throw new ArgumentException($"Element „{name}” ma wartość zero. Wpisz liczbę większą od zera albo zostaw sam symbol.", nameof(value)) : resolved;
    }
}
