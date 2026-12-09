namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>A step changed the transfer function: a bug in the program (in the named rule), not a mistake of the user.</summary>
public sealed class ReductionCheckException : InvalidOperationException
{
    /// <summary>Creates the exception for a rule.</summary>
    public ReductionCheckException(string ruleId, string message)
        : base(message)
    {
        RuleId = ruleId;
    }

    /// <summary>Identifier of the rule whose step failed the check.</summary>
    public string RuleId { get; }
}
