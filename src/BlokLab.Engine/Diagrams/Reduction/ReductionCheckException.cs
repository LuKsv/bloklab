// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>A step changed the transfer function: a bug in the program (in the named rule), not a mistake of the user.</summary>
// Wyjątek: krok nie przeszedł sprawdzenia; dziedziczy po InvalidOperationException.
public sealed class ReductionCheckException : InvalidOperationException
{
    /// <summary>Creates the exception for a rule.</summary>
    // Konstruktor: reguła i komunikat.
    public ReductionCheckException(string ruleId, string message)
        : base(message)
    {
        // Zapamiętujemy regułę.
        RuleId = ruleId;
    }

    /// <summary>Identifier of the rule whose step failed the check.</summary>
    // Id reguły.
    public string RuleId { get; }
}
