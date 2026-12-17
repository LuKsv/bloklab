namespace BlokLab.WinForms.Solving;

/// <summary>The line under the title of a solution that names the checks the result passed.</summary>
public static class VerifiedText
{
    /// <summary>„Sprawdzone: warunki początkowe, podstawienie do równania i transformata wyniku”.</summary>
    public static string Line(IReadOnlyList<string> methods)
    {
        ArgumentNullException.ThrowIfNull(methods);
        string list = methods.Count <= 1
            ? string.Concat(methods)
            : string.Join(", ", methods.Take(methods.Count - 1)) + Ui.ListLastSeparator + methods[^1];
        return string.Format(Ui.StatusLine, Ui.SolutionVerifiedByTitle, list);
    }
}
