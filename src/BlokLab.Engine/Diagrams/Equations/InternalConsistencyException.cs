// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Signals a disagreement between independently calculated diagram transfers.</summary>
// Wyjątek: dwie metody dały różne wyniki; dziedziczy po InvalidOperationException.
public sealed class InternalConsistencyException : InvalidOperationException
{
    /// <summary>Creates a consistency error for one input-to-output pair.</summary>
    /// <param name="inputName">Input involved in the disagreement.</param>
    /// <param name="outputName">Output involved in the disagreement.</param>
    /// <param name="masonResult">Transfer calculated by Mason's method.</param>
    /// <param name="cramerResult">Transfer calculated by Cramer's rule.</param>
    // Konstruktor: para i oba wyniki.
    public InternalConsistencyException(
        string inputName,
        string outputName,
        RationalFunction? masonResult,
        RationalFunction? cramerResult)
        : base(CreateMessage(inputName, outputName, masonResult, cramerResult))
    {
        // Wejście.
        InputName = inputName;
        // Wyjście.
        OutputName = outputName;
        // Wynik Masona.
        MasonResult = masonResult;
        // Wynik Cramera.
        CramerResult = cramerResult;
    }

    /// <summary>Name of the input in the mismatched pair.</summary>
    // Wejście.
    public string InputName { get; }

    /// <summary>Name of the output in the mismatched pair.</summary>
    // Wyjście.
    public string OutputName { get; }

    /// <summary>Transfer calculated by Mason's method.</summary>
    // Wynik Masona.
    public RationalFunction? MasonResult { get; }

    /// <summary>Transfer calculated by Cramer's rule.</summary>
    // Wynik Cramera.
    public RationalFunction? CramerResult { get; }

    // Komunikat.
    private static string CreateMessage(
        string inputName,
        string outputName,
        RationalFunction? masonResult,
        RationalFunction? cramerResult)
    {
        // Wejście nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        // Wyjście nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(outputName);
        // Tekst Masona.
        string mason = masonResult?.ToString() ?? "układ osobliwy";
        // Tekst Cramera.
        string cramer = cramerResult?.ToString() ?? "układ osobliwy";
        // Komunikat.
        return $"Błąd spójności programu dla pary {outputName}/{inputName}: Mason = {mason}, Cramer = {cramer}.";
    }
}
