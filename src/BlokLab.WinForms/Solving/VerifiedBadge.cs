// Typy rozwiązania (kroki, werdykty).
using BlokLab.Engine.Solutions;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>The badge under the result (LDZ-010): „Sprawdzone 3 metodami” with the list of methods, and whether the methods agree.</summary>
// Odznaka sprawdzeń (klasa statyczna).
public static class VerifiedBadge
{
    /// <summary>„✓ Sprawdzone 1 metodą”, „✓ Sprawdzone 3 metodami”.</summary>
    // Tekst odznaki z liczbą metod.
    public static string Text(int count) =>
        // Jedna metoda ma inną końcówkę niż kilka.
        count == 1 ? Ui.VerifiedBadgeOne : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.VerifiedBadgeFormat, count);

    /// <summary>The methods one under another, each after a check mark.</summary>
    // Lista metod w osobnych wierszach.
    public static string List(IReadOnlyList<string> methods)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(methods);
        // Każda metoda w swoim wierszu.
        return string.Join(Environment.NewLine, methods.Select(method => Ui.VerifiedBadgeItem + method));
    }

    /// <summary>False when a check of <paramref name="solution"/> says „niezgodne”: then the result must not be shown.</summary>
    // Czy wszystkie sprawdzenia są zgodne.
    public static bool IsConsistent(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Żaden krok sprawdzenia nie ma werdyktu „niezgodne”.
        return !solution.Steps.Any(step => step.Kind == StepKind.Check && step.Verdict?.StartsWith("niezgodne", StringComparison.Ordinal) == true);
    }
}
