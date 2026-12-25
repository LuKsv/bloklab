// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>An expected transfer expression, used by examples and command-line checks.</summary>
/// <param name="OutputName">Name of the output signal.</param>
/// <param name="InputName">Name of the input signal.</param>
/// <param name="Expression">Expected transfer expression.</param>
/// <param name="Mode">Whether to compare before or after value substitution.</param>
// Oczekiwany wynik: wyjście, wejście, wzór, sposób porównania.
public sealed record DiagramExpectation(
    string OutputName,
    string InputName,
    string Expression,
    DiagramExpectationMode Mode = DiagramExpectationMode.Symbolic);
