namespace BlokLab.Engine.Solutions;

/// <summary>The kind of a block of a solution, as in the classes (docs/STYL.md): the data, the steps, the boxed result, the notes and the checks.</summary>
public enum StepKind
{
    /// <summary>An ordinary step of the reasoning, numbered.</summary>
    Step,

    /// <summary>„Dane”: the task and what is sought (f(t) = ?).</summary>
    Data,

    /// <summary>„Wynik”: the result in a frame, the expanded and the collapsed form.</summary>
    Result,

    /// <summary>„Uwagi”: comments on the method.</summary>
    Notes,

    /// <summary>„Sprawdzenie”: one check with its verdict („zgodne z warunkiem początkowym”).</summary>
    Check,
}
