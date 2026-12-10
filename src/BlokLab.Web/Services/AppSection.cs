namespace BlokLab.Web.Services;

/// <summary>A section (dział) of the application: a tile on the start page and a tab in the top bar.</summary>
/// <param name="Id">Stable identifier.</param>
/// <param name="Title">Name shown to the user (Polish).</param>
/// <param name="Lead">One-line description for the tile.</param>
/// <param name="Href">Relative address of the section, or null while it is not ready ("wkrótce").</param>
/// <param name="Paths">First path segments that belong to the section (so its tab stays active on subpages).</param>
public sealed record AppSection(string Id, string Title, string Lead, string? Href, IReadOnlyList<string> Paths)
{
    /// <summary>True when the section can be opened.</summary>
    public bool IsAvailable => Href is not null;

    /// <summary>The sections in the order of the tabs; add new ones here (and give them a page with the address from <c>Href</c>).</summary>
    public static IReadOnlyList<AppSection> All { get; } =
    [
        new("blocks", Ui.SectionBlocks, Ui.SectionBlocksLead, "schematy", ["schematy", "tekst", "wyrazenie", "przyklady"]),
        new("electrical", Ui.SectionElectrical, Ui.SectionElectricalLead, null, []),
        new("mechanical", Ui.SectionMechanical, Ui.SectionMechanicalLead, null, []),
        new("time", Ui.SectionTime, Ui.SectionTimeLead, null, []),
        new("frequency", Ui.SectionFrequency, Ui.SectionFrequencyLead, null, []),
    ];

    /// <summary>The section a relative address belongs to, or null (home page, help, about).</summary>
    public static AppSection? For(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        string first = relativePath.Split(['/', '?', '#'], 2)[0];
        return All.FirstOrDefault(section => section.Paths.Contains(first, StringComparer.Ordinal));
    }
}
