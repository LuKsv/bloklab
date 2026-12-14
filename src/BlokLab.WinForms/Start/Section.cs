namespace BlokLab.WinForms.Start;

/// <summary>An ordinary section: fixed texts and, when it exists, a factory of its window.</summary>
public sealed class Section : ISection
{
    private readonly Func<Form>? _factory;

    /// <summary>A section; without <paramref name="factory"/> it is announced only.</summary>
    public Section(string id, string title, string description, StartSection kind, Func<Form>? factory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(description);
        Id = id;
        Title = title;
        Description = description;
        Kind = kind;
        _factory = factory;
    }

    /// <inheritdoc/>
    public string Id { get; }

    /// <inheritdoc/>
    public string Title { get; }

    /// <inheritdoc/>
    public string Description { get; }

    /// <inheritdoc/>
    public StartSection Kind { get; }

    /// <inheritdoc/>
    public bool IsAvailable => _factory is not null;

    /// <inheritdoc/>
    public Form? CreateWindow() => _factory?.Invoke();
}
