// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>The line under the title of a solution that names the checks the result passed.</summary>
// Linia „Sprawdzono” (klasa statyczna).
public static class VerifiedText
{
    /// <summary>„Sprawdzone: warunki początkowe, podstawienie do równania i transformata wyniku”.</summary>
    // Tekst z metodami.
    public static string Line(IReadOnlyList<string> methods)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(methods);
        // Lista: „a, b i c”.
        string list = methods.Count <= 1
            ? string.Concat(methods)
            : string.Join(", ", methods.Take(methods.Count - 1)) + Ui.ListLastSeparator + methods[^1];
        // Linia.
        return string.Format(Ui.StatusLine, Ui.SolutionVerifiedByTitle, list);
    }
}
