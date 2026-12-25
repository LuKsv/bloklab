// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The outcome of checking a final answer.</summary>
// Wyliczenie: ocena odpowiedzi.
public enum AnswerVerdict
{
    /// <summary>The answer is the transfer function, in any equivalent form.</summary>
    // Dobra.
    Correct,

    /// <summary>The answer is a different function.</summary>
    // Zła.
    Wrong,

    /// <summary>The text of the answer cannot be read as an expression.</summary>
    // Nieczytelna.
    Unreadable,
}
