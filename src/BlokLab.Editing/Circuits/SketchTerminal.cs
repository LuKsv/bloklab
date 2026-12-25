// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>A terminal of an element of the sketch: the element and its pin (0 = plus, 1 = minus; a ground has only pin 0).</summary>
// Końcówka elementu szkicu: nazwa elementu i numer końcówki.
public readonly record struct SketchTerminal(string Element, int Pin);
