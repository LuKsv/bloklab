// Biblioteki: interfejsy kolekcji i kolekcje niezmienne.
using System.Collections;
using System.Collections.Immutable;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// Immutable list with value equality (equal when the items are equal, in order), for use inside records:
/// <see cref="ImmutableArray{T}"/> and arrays compare by reference.
/// </summary>
// Niezmienna lista porównywana po wartościach elementów (zwykłe tablice porównują się po referencji); klasa generyczna.
public sealed class ValueList<T> : IReadOnlyList<T>, IEquatable<ValueList<T>>
{
    // Elementy w niezmiennej tablicy.
    private readonly ImmutableArray<T> _items;

    /// <summary>Creates a list of <paramref name="items"/> (copied).</summary>
    // Konstruktor kopiuje podane elementy.
    public ValueList(IEnumerable<T> items)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(items);
        // Kopiujemy elementy do niezmiennej tablicy.
        _items = [.. items];
    }

    /// <summary>The empty list.</summary>
    // Lista pusta.
    public static ValueList<T> Empty { get; } = new([]);

    /// <inheritdoc/>
    // Liczba elementów (interfejs IReadOnlyList).
    public int Count => _items.Length;

    /// <inheritdoc/>
    // Indeksator: element o danym numerze.
    public T this[int index] => _items[index];

    /// <inheritdoc/>
    // Enumerator do pętli foreach.
    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();

    // Wersja enumeratora dla starszego interfejsu IEnumerable (jawna implementacja interfejsu).
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    // Równość: te same elementy w tej samej kolejności.
    public bool Equals(ValueList<T>? other) =>
        other is not null && _items.AsSpan().SequenceEqual(other._items.AsSpan(), EqualityComparer<T>.Default);

    /// <inheritdoc/>
    // Równość z dowolnym obiektem.
    public override bool Equals(object? obj) => Equals(obj as ValueList<T>);

    /// <inheritdoc/>
    // Skrót liczony ze wszystkich elementów.
    public override int GetHashCode()
    {
        // Obiekt do liczenia skrótu.
        var hash = new HashCode();
        // Przechodzimy po elementach.
        foreach (T item in _items)
        {
            // Każdy element wchodzi do skrótu.
            hash.Add(item);
        }

        // Zwracamy skrót.
        return hash.ToHashCode();
    }

    /// <summary>The items, e.g. <c>[a, b]</c>.</summary>
    // Tekst listy, np. "[a, b]".
    public override string ToString() => $"[{string.Join(", ", _items)}]";
}
