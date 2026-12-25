// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>The kind of a block of a solution, as in the classes (docs/STYL.md): the data, the steps, the boxed result, the notes and the checks.</summary>
// Rodzaj kroku rozwiązania.
public enum StepKind
{
    /// <summary>An ordinary step of the reasoning, numbered.</summary>
    // Zwykły krok z numerem.
    Step,

    /// <summary>„Dane”: the task and what is sought (f(t) = ?).</summary>
    // Dane zadania.
    Data,

    /// <summary>„Wynik”: the result in a frame, the expanded and the collapsed form.</summary>
    // Wynik.
    Result,

    /// <summary>„Uwagi”: comments on the method.</summary>
    // Uwagi.
    Notes,

    /// <summary>„Sprawdzenie”: one check with its verdict („zgodne z warunkiem początkowym”).</summary>
    // Sprawdzenie drugą metodą.
    Check,

    /// <summary>„Wstęp teoretyczny”: the formulas of the theory used in the solution (LTR-029), before the data.</summary>
    // Wstęp teoretyczny.
    Theory,
}
