// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The verdict on a student's step: correct, or what is wrong and how to repair it.</summary>
/// <param name="Kind">The kind of mistake, <see cref="MistakeKind.None"/> when the step is correct.</param>
/// <param name="Message">Short Polish statement of the verdict.</param>
/// <param name="Hint">Polish hint on how to repair the step, or null when there is none.</param>
/// <param name="FirstChanged">The first signal along the flow whose transfer changed, or null when the step is correct.</param>
/// <param name="ElementId">Id of the element to highlight (the element the repair concerns), or null.</param>
/// <param name="FixValue">For compensation mistakes the value the compensating block should have (for example <c>1/G2</c>), otherwise null.</param>
// Ocena kroku: rodzaj błędu, komunikat, podpowiedź, pierwsza zmiana, element.
public sealed record StepDiagnosis(MistakeKind Kind, string Message, string? Hint, SignalChange? FirstChanged, string? ElementId, string? FixValue)
{
    /// <summary>Whether the step kept the system the same.</summary>
    // Czy krok poprawny.
    public bool IsCorrect => Kind == MistakeKind.None;
}
