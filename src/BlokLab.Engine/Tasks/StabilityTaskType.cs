// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>Stability of a characteristic polynomial (or of the denominator of a transfer function) by the Routh and Hurwitz criteria, with conditions on one parameter.</summary>
// Typ zadania: stabilność (Routh i Hurwitz). Implementuje interfejs ITaskType.
public sealed class StabilityTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "stabilnosc";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Stabilność";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Kryterium Routha i Hurwitza dla wielomianu charakterystycznego, także z parametrem K (warunki na K).";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "stability";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/stabilnosc";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "s^3 + 3*s^2 + 2*s + K";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Wielomian z tekstu.
        CharacteristicInput parsed = CharacteristicPolynomial.Parse(input);
        // Błędny zapis.
        if (parsed.Polynomial is not CharacteristicPolynomial polynomial)
        {
            // Komunikat.
            return TaskResult.Failure([parsed.Error ?? "Nie udało się odczytać wielomianu."]);
        }

        // Tablica Routha i wniosek.
        List<Solution> solutions = [RouthExplainer.Explain(RouthTable.Build(polynomial, resolveSpecialCases: true)), HurwitzCriterion.Explain(polynomial), Conclusion(polynomial)];
        // Wynik.
        return new TaskResult(solutions);
    }

    // Wniosek o stabilności (dla parametru: warunki).
    private static Solution Conclusion(CharacteristicPolynomial polynomial)
    {
        // Tekst wniosku.
        string text;
        // Metody sprawdzenia.
        List<string> verified = [];
        // Wielomian liczbowy.
        if (polynomial.IsNumeric)
        {
            // Werdykt Routha.
            RouthVerdict? verdict = RouthCriterion.Judge(polynomial);
            // Uzasadnienie werdyktu.
            text = verdict is null ? "Nie udało się rozstrzygnąć stabilności." : verdict.Justification;
            // Hurwitz daje ten sam wynik.
            if (verdict is not null && HurwitzCriterion.IsStable(polynomial) is { } hurwitz && hurwitz == (verdict.Stability == RouthStability.AsymptoticallyStable))
            {
                // Dwie metody.
                verified.AddRange(["kryterium Routha", "kryterium Hurwitza"]);
            }
        }
        // Wielomian z parametrem.
        else
        {
            // Warunki na parametr.
            ParameterConditions? conditions = RouthConditions.Solve(polynomial);
            // Tekst warunków.
            text = conditions is null
                ? "Warunki na parametr da się wyznaczyć tylko dla jednego parametru."
                : $"Układ jest stabilny asymptotycznie dla: {conditions.Text()}.";
        }

        // Wniosek jako wzór.
        MathNode result = new MathNode.Text(text);
        // Rozwiązanie z wnioskiem.
        return new Solution("Wniosek o stabilności", "Kryteria algebraiczne", [], result, verifiedBy: verified.Count > 0 ? verified : null);
    }
}
