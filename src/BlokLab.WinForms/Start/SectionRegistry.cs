// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>
/// The list of sections in the order the start screen shows them. Adding a section (the electrical one, later) means adding
/// an entry here; the start screen itself does not change.
/// </summary>
// Rejestr działów.
public sealed class SectionRegistry
{
    /// <summary>A registry of <paramref name="sections"/> (ids must be unique).</summary>
    // Konstruktor.
    public SectionRegistry(IEnumerable<ISection> sections)
    {
        // Działy nie mogą być null.
        ArgumentNullException.ThrowIfNull(sections);
        // Wszystkie.
        All = [.. sections];
        // Powtórzony identyfikator.
        string? duplicate = All.GroupBy(section => section.Id, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1)?.Key;
        // Jest powtórzony…
        if (duplicate is not null)
        {
            // …błąd programu.
            throw new ArgumentException($"Two sections have the id '{duplicate}'.", nameof(sections));
        }
    }

    /// <summary>The sections in the order of the start screen.</summary>
    // Wszystkie działy.
    public IReadOnlyList<ISection> All { get; }

    /// <summary>The sections that can be opened now.</summary>
    // Dostępne działy.
    public IEnumerable<ISection> Available => All.Where(section => section.IsAvailable);

    /// <summary>
    /// The sections of the program: in the order of D23: the Laplace transform, electrical, mechanical, block diagrams (with <paramref name="blocksWindow"/> as
    /// its window; announced only when null; the same for <paramref name="laplaceWindow"/> and <paramref name="electricalWindow"/> and <paramref name="mechanicalWindow"/>), time and frequency characteristics. A section without a window is announced („wkrótce”).
    /// </summary>
    // Domyślne działy (kolejność z D-decyzji).
    public static SectionRegistry Default(Func<Form>? blocksWindow = null, Func<Form>? laplaceWindow = null, Func<Form>? electricalWindow = null, Func<Form>? mechanicalWindow = null) => new(
    [
        new Section("laplace", Ui.SectionLaplace, Ui.SectionLaplaceLead, StartSection.Laplace, laplaceWindow),
        new Section("electrical", Ui.SectionElectrical, Ui.SectionElectricalLead, StartSection.Electrical, electricalWindow),
        new Section("mechanical", Ui.SectionMechanical, Ui.SectionMechanicalLead, StartSection.Mechanical, mechanicalWindow),
        new Section("blocks", Ui.SectionBlocks, Ui.SectionBlocksLead, StartSection.Blocks, blocksWindow),
        new Section("time", Ui.SectionTime, Ui.SectionTimeLead, StartSection.Time),
        new Section("frequency", Ui.SectionFrequency, Ui.SectionFrequencyLead, StartSection.Frequency),
    ]);

    /// <summary>The section with <paramref name="id"/>, or null.</summary>
    // Dział po identyfikatorze.
    public ISection? Find(string id) => All.FirstOrDefault(section => string.Equals(section.Id, id, StringComparison.Ordinal));

    /// <summary>The section of <paramref name="kind"/>, or null.</summary>
    // Dział po rodzaju.
    public ISection? Find(StartSection kind) => All.FirstOrDefault(section => section.Kind == kind);

    /// <summary>Opens <paramref name="id"/>: its window, or null when there is no such section or it is not available.</summary>
    // Otwiera okno działu (albo null).
    public Form? Open(string id) => Find(id) is { IsAvailable: true } section ? section.CreateWindow() : null;
}
