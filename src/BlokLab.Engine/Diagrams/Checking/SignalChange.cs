// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>A signal (the output of one element) whose transfer from an input differs between two versions of a diagram.</summary>
/// <param name="ElementId">Id of the element, the same in both versions.</param>
/// <param name="ElementName">Name of the element in the first version.</param>
/// <param name="InputName">Input the transfer starts at.</param>
/// <param name="Before">Transfer from the input to the signal in the first version.</param>
/// <param name="After">Transfer from the input to the signal in the second version.</param>
// Zmiana sygnału w elemencie: element, wejście, sygnał przed i po.
public sealed record SignalChange(string ElementId, string ElementName, string InputName, RationalFunction? Before, RationalFunction? After);
