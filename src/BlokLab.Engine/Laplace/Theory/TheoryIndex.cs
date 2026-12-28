// Niezmienne tablice.
using System.Collections.Immutable;
// Zapis wzorów jako tekst.
using BlokLab.Algebra.Display;
// Kroki rozwiązania.
using BlokLab.Engine.Solutions;

// Przestrzeń nazw kompendium teorii.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>
/// Finds the chapters of <see cref="LaplaceTheory"/>: by words („residuum”, „splot”, „pochodna”) and by the kind of a step
/// of a solution (its rule), for the links „dlaczego?” (LDZ-034).
/// </summary>
// Indeks kompendium (klasa statyczna).
public static class TheoryIndex
{
    // Rodzaje kroków (przedrostek reguły) i ich rozdziały; dłuższy przedrostek wygrywa.
    private static readonly (string Rule, string Section)[] Links =
    [
        // Wstęp teoretyczny: definicja.
        ("theory.intro", "definition"),
        // Dane zadania: metoda operatorowa.
        ("dane", "operator-method"),
        // Porządkowanie równania.
        ("porzadek", "operator-method"),
        // Liniowość (W1): własności.
        ("W1", "properties"),
        // Transformata pochodnych (W5).
        ("W5", "derivative"),
        // Wyznaczanie X(s).
        ("algebra", "operator-method"),
        // Ułamki proste w równaniu.
        ("ulamki", "partial-fractions"),
        // Część rozwiązania.
        ("czesc", "partial-fractions"),
        // Odwrotna z tablicy.
        ("tablica", "table"),
        // Wynik.
        ("wynik", "operator-method"),
        // Sprawdzenie warunków początkowych.
        ("sprawdzenie", "value-theorems"),
        // Residua.
        ("laplace.residues.", "residues"),
        // Ułamki proste.
        ("laplace.pf.", "partial-fractions"),
        // Porównanie współczynników.
        ("laplace.coefficients.", "partial-fractions"),
        // Dopełnienie do kwadratu.
        ("laplace.table.square", "completing-square"),
        // Rozkład na ułamki przed tablicą.
        ("laplace.table.fractions", "partial-fractions"),
        // Pozostałe kroki z tablicą.
        ("laplace.table.", "table"),
        // Transformata w przód z tablicy.
        ("laplace.forward.", "table"),
        // Przygotowanie funkcji do odwrotnej.
        ("laplace.inverse.", "table"),
        // Opóźnienie (własność przesunięcia w czasie).
        ("laplace.delay.", "properties"),
        // Splot.
        ("laplace.convolution.", "convolution"),
        // Wartość początkowa i końcowa.
        ("laplace.values.", "value-theorems"),
        // Odpowiedź: transformata wejścia.
        ("laplace.response.transform", "table"),
        // Odpowiedź: ułamki.
        ("laplace.response.fractions", "partial-fractions"),
        // Odpowiedź: tablica.
        ("laplace.response.table", "table"),
        // Dane zadania „znajdź oryginał”.
        ("blocks.data", "original"),
        // Wynik: oryginał dla t ≥ 0.
        ("blocks.result", "original"),
        // Uwagi do wyniku.
        ("blocks.notes", "original"),
    ];

    // Sprawdzenia (reguła blocks.check) rozpoznajemy po tytule: słowo i rozdział, pierwsze pasujące wygrywa.
    private static readonly (string Word, string Section)[] Checks =
    [
        // Druga droga przez ułamki proste.
        ("ułamki", "partial-fractions"),
        // Porównanie współczynników.
        ("współczynniki", "partial-fractions"),
        // Residua.
        ("residu", "residues"),
        // Wartość początkowa i końcowa.
        ("wartoś", "value-theorems"),
        // Splot.
        ("splot", "convolution"),
        // Transformata wyniku z tablicy.
        ("transformata", "table"),
    ];

    /// <summary>The key of the chapter that explains <paramref name="step"/>; checks are told apart by their title.</summary>
    // Szuka rozdziału dla kroku.
    public static bool TryFindSection(SolutionStep step, out string sectionId)
    {
        // Krok nie może być null.
        ArgumentNullException.ThrowIfNull(step);
        // Sprawdzenie: po tytule…
        if (step.RuleId == "blocks.check")
        {
            // …pierwsze pasujące słowo…
            (string Word, string Section) check = Checks.FirstOrDefault(check => step.Title.Contains(check.Word, StringComparison.CurrentCultureIgnoreCase));
            // …rozdział…
            sectionId = check.Section ?? string.Empty;
            // …znaleziony?
            return check.Section is not null;
        }

        // Inne kroki: po regule.
        return TryFindSection(step.RuleId, out sectionId);
    }

    /// <summary>The key of the chapter that explains a step with rule <paramref name="ruleId"/>; false for a rule with no chapter.</summary>
    // Szuka rozdziału dla reguły kroku.
    public static bool TryFindSection(string ruleId, out string sectionId)
    {
        // Reguła nie może być null.
        ArgumentNullException.ThrowIfNull(ruleId);
        // Najdłuższy pasujący przedrostek (dokładny dla krótkich kluczy bez kropki).
        (string Rule, string Section) link = Links
            .Where(link => link.Rule.EndsWith('.') ? ruleId.StartsWith(link.Rule, StringComparison.Ordinal) : ruleId == link.Rule || ruleId.StartsWith(link.Rule + ".", StringComparison.Ordinal))
            .OrderByDescending(link => link.Rule.Length)
            .FirstOrDefault();
        // Wynik.
        sectionId = link.Section ?? string.Empty;
        // Znaleziony?
        return link.Section is not null;
    }

    /// <summary>The whole text of a chapter (title, explanation, formulas, derivations, example) for searching.</summary>
    // Cały tekst rozdziału.
    public static string TextOf(TheorySection section)
    {
        // Rozdział nie może być null.
        ArgumentNullException.ThrowIfNull(section);
        // Części tekstu.
        IEnumerable<string> parts = new[] { section.Title, section.Explanation }
            // Wzory.
            .Concat(section.Formulas.Select(TextFormatter.Format))
            // Wyprowadzenia.
            .Concat(section.Derivations.SelectMany(derivation => derivation.Lines.Select(TextFormatter.Format).Prepend(derivation.Reference).Append(derivation.Result)))
            // Przykład.
            .Concat(section.Example is null ? [] : section.Example.Formulas.Select(TextFormatter.Format).Prepend(section.Example.Text));
        // Razem.
        return string.Join(" ", parts);
    }

    /// <summary>
    /// The chapters whose text has every word of <paramref name="query"/>, in the order of reading. A word matches by its stem
    /// (without the last two letters, at least four), so „residuum” finds „residuów” and „pochodna” finds „pochodnej”.
    /// </summary>
    // Wyszukiwanie rozdziałów.
    public static ImmutableArray<TheorySection> Search(string query)
    {
        // Zapytanie nie może być null.
        ArgumentNullException.ThrowIfNull(query);
        // Rdzenie słów zapytania.
        string[] stems = [.. query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Stem)];
        // Rozdziały ze wszystkimi rdzeniami.
        return [.. LaplaceTheory.Sections.Where(section => stems.All(stem => TextOf(section).Contains(stem, StringComparison.CurrentCultureIgnoreCase)))];
    }

    // Rdzeń słowa: bez dwóch ostatnich liter, ale co najmniej cztery (krótsze słowa całe).
    private static string Stem(string word) => word.Length <= 4 ? word : word[..Math.Max(4, word.Length - 2)];
}
