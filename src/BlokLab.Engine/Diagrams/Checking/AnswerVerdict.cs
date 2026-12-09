namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The outcome of checking a final answer.</summary>
public enum AnswerVerdict
{
    /// <summary>The answer is the transfer function, in any equivalent form.</summary>
    Correct,

    /// <summary>The answer is a different function.</summary>
    Wrong,

    /// <summary>The text of the answer cannot be read as an expression.</summary>
    Unreadable,
}
