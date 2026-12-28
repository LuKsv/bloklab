// Biblioteki: atrybuty analizy null, algebra, zapis zadań, liczby przybliżone, czas i rozwiązania.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The task „znajdź oryginał” (LDZ-006): F(s) typed by the user is inverted step by step by the method of the classes
/// (<see cref="DecompositionStrategy"/>); when that method cannot explain the function, its alternatives are tried in order.
/// A delay e^(−as) goes through <see cref="DelayedInverse"/>.
/// </summary>
// Oryginał funkcji F(s) krok po kroku, metodą wybraną jak na zajęciach.
public static class OriginalExplainer
{
    /// <summary>Like the other overload, with only the steps of <paramref name="level"/> (LTR-023); the result does not change.</summary>
    // Rozwiązanie na wybranym poziomie szczegółowości.
    public static bool TryExplain(SFunctionTask task, DetailLevel level, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        // Pełne rozwiązanie…
        if (!TryExplain(task, out Solution? full, out message))
        {
            // …nie wyszło.
            solution = null;
            // Porażka.
            return false;
        }

        // …przycięte do poziomu.
        solution = SolutionDetail.Apply(full, level);
        // Sukces.
        return true;
    }

    /// <summary>The steps of the inverse transform of <paramref name="task"/>; false with a Polish message when no method explains it.</summary>
    // Rozwiązanie zadania „znajdź oryginał”.
    public static bool TryExplain(SFunctionTask task, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Poza limitami (stopień, krotność, liczba składników)…
        if (InverseLimits.Check(task.Function) is { } tooLarge)
        {
            // …bez rozwiązania…
            solution = null;
            // …z powodem.
            message = tooLarge;
            // Porażka.
            return false;
        }

        // Z opóźnieniem e^(−as)…
        if (!task.Delay.IsZero)
        {
            // …przez twierdzenie o przesunięciu, z nazwami z zadania.
            bool delayed = DelayedInverse.TryExplain([new DelayedImage(task.Function, task.Delay)], out solution, out message);
            // Nazwy zadania.
            solution = solution is null ? null : OriginalNames.Apply(solution, task);
            // Wynik.
            return delayed;
        }

        // Wybór metody jak na zajęciach.
        DecompositionChoice choice = DecompositionStrategy.Choose(task.Function, LaplaceTaskKind.Inverse);
        // Pierwszy powód porażki.
        string? first = null;
        // Metoda wybrana, potem pozostałe…
        foreach (InverseMethod method in choice.Alternatives.Prepend(choice.Method))
        {
            // …udało się…
            if (TryExplain(method, task.Function, out solution, out string? why))
            {
                // …postać i nazwy z zadania…
                solution = OriginalNames.Apply(solution, task);
                // …bez komunikatu…
                message = null;
                // …sukces.
                return true;
            }

            // …zapamiętujemy pierwszy powód.
            first ??= why;
        }

        // Brak rozwiązania.
        solution = null;
        // Komunikat pierwszej metody.
        message = first ?? "Nie udało się znaleźć oryginału tej funkcji. Sprawdź zapis F(s).";
        // Porażka.
        return false;
    }

    // Jedna metoda: residua, przybliżenie albo rozkład z dopełnieniem do kwadratu (tablica też idzie tą drogą).
    private static bool TryExplain(InverseMethod method, RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message) => method switch
    {
        // Residua.
        InverseMethod.Residues => ResidueInverse.TryExplain(function, out solution, out message),
        // Bieguny przybliżone.
        InverseMethod.Approximate => ApproximateInverse.TryExplain(function, out solution, out message),
        // Tablica, ułamki proste i dopełnienie do kwadratu.
        _ => CompletingSquare.TryExplain(function, out solution, out message),
    };
}
