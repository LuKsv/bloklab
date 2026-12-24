// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>An ordinary section: fixed texts and, when it exists, a factory of its window.</summary>
// Dział z fabryką okna; realizuje interfejs ISection.
public sealed class Section : ISection
{
    // Fabryka okna (albo brak).
    private readonly Func<Form>? _factory;

    /// <summary>A section; without <paramref name="factory"/> it is announced only.</summary>
    // Konstruktor.
    public Section(string id, string title, string description, StartSection kind, Func<Form>? factory = null)
    {
        // Identyfikator nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        // Tytuł nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        // Opis nie może być null.
        ArgumentNullException.ThrowIfNull(description);
        // Identyfikator.
        Id = id;
        // Tytuł.
        Title = title;
        // Opis.
        Description = description;
        // Rodzaj.
        Kind = kind;
        // Fabryka.
        _factory = factory;
    }

    /// <inheritdoc/>
    // Identyfikator.
    public string Id { get; }

    /// <inheritdoc/>
    // Tytuł.
    public string Title { get; }

    /// <inheritdoc/>
    // Opis.
    public string Description { get; }

    /// <inheritdoc/>
    // Rodzaj.
    public StartSection Kind { get; }

    /// <inheritdoc/>
    // Dostępny, gdy jest fabryka.
    public bool IsAvailable => _factory is not null;

    /// <inheritdoc/>
    // Tworzy okno.
    public Form? CreateWindow() => _factory?.Invoke();
}
