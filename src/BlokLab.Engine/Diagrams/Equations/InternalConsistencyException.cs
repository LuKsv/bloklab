using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Signals a disagreement between independently calculated diagram transfers.</summary>
public sealed class InternalConsistencyException : InvalidOperationException
{
    /// <summary>Creates a consistency error for one input-to-output pair.</summary>
    /// <param name="inputName">Input involved in the disagreement.</param>
    /// <param name="outputName">Output involved in the disagreement.</param>
    /// <param name="masonResult">Transfer calculated by Mason's method.</param>
    /// <param name="cramerResult">Transfer calculated by Cramer's rule.</param>
    public InternalConsistencyException(
        string inputName,
        string outputName,
        RationalFunction? masonResult,
        RationalFunction? cramerResult)
        : base(CreateMessage(inputName, outputName, masonResult, cramerResult))
    {
        InputName = inputName;
        OutputName = outputName;
        MasonResult = masonResult;
        CramerResult = cramerResult;
    }

    /// <summary>Name of the input in the mismatched pair.</summary>
    public string InputName { get; }

    /// <summary>Name of the output in the mismatched pair.</summary>
    public string OutputName { get; }

    /// <summary>Transfer calculated by Mason's method.</summary>
    public RationalFunction? MasonResult { get; }

    /// <summary>Transfer calculated by Cramer's rule.</summary>
    public RationalFunction? CramerResult { get; }

    private static string CreateMessage(
        string inputName,
        string outputName,
        RationalFunction? masonResult,
        RationalFunction? cramerResult)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputName);
        string mason = masonResult?.ToString() ?? "układ osobliwy";
        string cramer = cramerResult?.ToString() ?? "układ osobliwy";
        return $"Błąd spójności programu dla pary {outputName}/{inputName}: Mason = {mason}, Cramer = {cramer}.";
    }
}
