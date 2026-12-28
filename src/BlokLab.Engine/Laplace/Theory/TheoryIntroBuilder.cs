// Biblioteki: wyrażenia regularne, wzory, tablice transformat i rozwiązania.
using System.Text.RegularExpressions;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw teorii transformaty Laplace’a.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>
/// The introduction „Wstęp teoretyczny” of a solution (LTR-029): only the theory the solution used, taken from
/// <see cref="LaplaceTheory"/>: the definition, the entries of the table and the properties named in the steps, the residue formula
/// for simple and multiple poles, the transforms of the derivatives up to the order of the equation, completing the square and the
/// initial value theorem of the checks. „Pełny wstęp” takes the whole compendium.
/// </summary>
// Buduje wstęp teoretyczny dopasowany do rozwiązania.
public static partial class TheoryIntroBuilder
{
    /// <summary>The rule id of the introduction step.</summary>
    // Identyfikator kroku wstępu.
    public const string RuleId = "theory.intro";

    /// <summary>The solution with the introduction as its first block (an earlier introduction is replaced).</summary>
    // Rozwiązanie ze wstępem na początku.
    public static Solution Build(Solution solution, TheoryLevel level = TheoryLevel.Explained, bool full = false)
    {
        // Rozwiązanie musi być podane.
        ArgumentNullException.ThrowIfNull(solution);
        // Wstęp.
        SolutionStep intro = Intro(solution, level, full);
        // Wstęp przed resztą kroków, bez wcześniejszego wstępu.
        return new Solution(solution.Title, solution.Method, [intro, .. solution.Steps.Where(step => step.Kind != StepKind.Theory)], solution.Result, solution.Warnings, solution.VerifiedBy);
    }

    /// <summary>The introduction step for the solution.</summary>
    // Krok „Wstęp teoretyczny”.
    public static SolutionStep Intro(Solution solution, TheoryLevel level = TheoryLevel.Explained, bool full = false)
    {
        // Rozwiązanie musi być podane.
        ArgumentNullException.ThrowIfNull(solution);
        // Części wstępu: całe kompendium albo tylko to, czego użyto.
        List<Part> parts = full ? [.. LaplaceTheory.Sections.Select(section => new Part(section, section.Formulas, section.Derivations))] : Used(solution);
        // Opis.
        RichTextBuilder body = new();
        // Wzory.
        List<MathNode> formulas = [];
        // Same wzory: opis to lista tematów.
        if (level == TheoryLevel.Formulas)
        {
            // Lista tematów.
            body.AddText($"Wzory użyte w rozwiązaniu: {string.Join(", ", parts.Select(part => part.Section.Title.ToLowerInvariant()))}.");
        }

        // Każda część.
        foreach (Part part in parts)
        {
            // Z wyjaśnieniem: tytuł i krótki opis rozdziału.
            if (level != TheoryLevel.Formulas)
            {
                // Akapit rozdziału.
                body.AddStrong(part.Section.Title + ". ").AddText(part.Section.Explanation + " ");
            }

            // Wzory części.
            formulas.AddRange(part.Formulas);
            // Z wyprowadzeniami: linie każdego wyprowadzenia.
            if (level == TheoryLevel.Derivations)
            {
                // Dopisujemy linie.
                formulas.AddRange(part.Derivations.SelectMany(derivation => derivation.Lines));
            }
        }

        // Krok wstępu.
        return new SolutionStep(1, "Wstęp teoretyczny", RuleId, body.Build(), formulas, kind: StepKind.Theory);
    }

    // Części kompendium użyte w rozwiązaniu, w kolejności rozdziałów.
    private static List<Part> Used(Solution solution)
    {
        // Tekst kroków toku (bez sprawdzeń, które wymieniają pozycje tablicy ogólnie).
        string work = string.Join("\n", solution.Steps.Where(step => step.Kind is not StepKind.Check and not StepKind.Theory).Select(Text));
        // Tekst sprawdzeń.
        string checks = string.Join("\n", solution.Steps.Where(step => step.Kind == StepKind.Check).Select(Text));
        // Identyfikatory reguł kroków.
        HashSet<string> rules = [.. solution.Steps.Select(step => step.RuleId)];
        // Użyte pozycje tablicy.
        SortedSet<int> table = Numbers(TablePattern(), work, LaplaceTable.Entries.Length);
        // Użyte własności.
        SortedSet<int> properties = Numbers(PropertyPattern(), work, LaplaceProperties.Entries.Length);
        // Części.
        List<Part> parts = [];
        // Definicja zawsze.
        TheorySection definition = LaplaceTheory.Section("definition");
        // Sam wzór definicji.
        parts.Add(new Part(definition, [definition.Formulas[0]], []));
        // Pozycje tablicy.
        if (table.Count > 0)
        {
            // Wyprowadzenia użytych pozycji (z rozdziału tablicy i rozdziału o skoku i impulsie).
            TheoryDerivation[] derivations = [.. LaplaceTheory.Section("step-impulse").Derivations.Concat(LaplaceTheory.Section("table").Derivations).Where(derivation => table.Contains(Number(derivation.Reference)) && derivation.Reference[0] == 'T')];
            // Część z pozycjami.
            parts.Add(new Part(LaplaceTheory.Section("table"), [.. table.Select(LaplaceTheory.TableFormula)], derivations));
        }

        // Własności poza pochodną (W5) i wartością początkową (W10), które mają osobne rozdziały.
        int[] other = [.. properties.Where(number => number is not 5 and not 10)];
        // Są takie.
        if (other.Length > 0)
        {
            // Rozdział własności.
            TheorySection section = LaplaceTheory.Section("properties");
            // Wzory i wyprowadzenia użytych własności.
            parts.Add(new Part(section, [.. other.Select(LaplaceTheory.PropertyFormula)], [.. section.Derivations.Where(derivation => other.Contains(Number(derivation.Reference)))]));
        }

        // Transformata pochodnych do rzędu równania.
        if (properties.Contains(5))
        {
            // Rząd: druga pochodna widać po ″, trzecia po ‴.
            int order = work.Contains('‴', StringComparison.Ordinal) ? 3 : work.Contains('″', StringComparison.Ordinal) ? 2 : 1;
            // Rozdział.
            TheorySection section = LaplaceTheory.Section("derivative");
            // ℒ[f′], ℒ[f″] i wzór ogólny dla wyższych rzędów.
            List<MathNode> formulas = [.. section.Formulas.Take(Math.Min(order, 2))];
            // Rząd 3 i wyżej: wzór ogólny W5.
            if (order >= 3)
            {
                // Dopisujemy.
                formulas.Add(section.Formulas[2]);
            }

            // Część z wyprowadzeniami pierwszej i drugiej pochodnej.
            parts.Add(new Part(section, formulas, [.. section.Derivations.Take(Math.Min(order, 2))]));
        }

        // Twierdzenie o wartości początkowej ze sprawdzenia.
        if ((checks.Contains("wartości początkowej", StringComparison.Ordinal) || checks.Contains("W10: ", StringComparison.Ordinal)) && checks.Contains("lim", StringComparison.Ordinal))
        {
            // Sam wzór W10.
            parts.Add(new Part(LaplaceTheory.Section("value-theorems"), [LaplaceTheory.PropertyFormula(10)], []));
        }

        // Metoda residuów.
        if (rules.Any(rule => rule.StartsWith("laplace.residues.", StringComparison.Ordinal)))
        {
            // Rozdział.
            TheorySection section = LaplaceTheory.Section("residues");
            // Suma residuów zawsze.
            List<MathNode> formulas = [section.Formulas[0]];
            // Biegun pojedynczy.
            if (rules.Contains("laplace.residues.pole"))
            {
                // Wzór dla bieguna pojedynczego.
                formulas.Add(section.Formulas[1]);
            }

            // Biegun wielokrotny.
            if (rules.Contains("laplace.residues.multiple"))
            {
                // Wzór dla bieguna n-krotnego.
                formulas.Add(section.Formulas[2]);
            }

            // Para zespolona.
            if (rules.Contains("laplace.residues.complex") || rules.Contains("laplace.residues.conjugate"))
            {
                // Wzór dla pary sprzężonej.
                formulas.Add(section.Formulas[3]);
            }

            // Część residuów.
            parts.Add(new Part(section, formulas, []));
        }

        // Dopełnienie do kwadratu.
        if (rules.Contains("laplace.table.square") || work.Contains("dopełn", StringComparison.Ordinal))
        {
            // Rozdział.
            TheorySection section = LaplaceTheory.Section("completing-square");
            // Trójmian i licznik.
            parts.Add(new Part(section, [section.Formulas[0], section.Formulas[1]], []));
        }

        // Części.
        return parts;
    }

    // Numery z etykiet T… albo W… w tekście, tylko istniejące (1…max).
    private static SortedSet<int> Numbers(Regex pattern, string text, int max) =>
        [.. pattern.Matches(text).Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).Where(number => number >= 1 && number <= max)];

    // Numer z etykiety: T5 → 5.
    private static int Number(string label) => int.Parse(label[1..], System.Globalization.CultureInfo.InvariantCulture);

    // Tekst kroku: tytuł, opis, wzory i werdykt sprawdzenia.
    private static string Text(SolutionStep step) =>
        string.Join("\n", [step.Title, step.Body.ToPlainText(), .. step.Formulas.Select(UnicodeFormatter.Format), step.Verdict ?? string.Empty]);

    // Etykieta pozycji tablicy: T1…T20 jako osobne słowo.
    [GeneratedRegex(@"\bT(\d{1,2})\b")]
    private static partial Regex TablePattern();

    // Etykieta własności: W1…W12 jako osobne słowo.
    [GeneratedRegex(@"\bW(\d{1,2})\b")]
    private static partial Regex PropertyPattern();

    // Część wstępu: rozdział, wybrane wzory i wyprowadzenia.
    private sealed record Part(TheorySection Section, IReadOnlyList<MathNode> Formulas, IReadOnlyList<TheoryDerivation> Derivations);
}
