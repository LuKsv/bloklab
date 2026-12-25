// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Controls the size and feedback structure of a generated diagram.</summary>
/// <param name="BlockCount">Number of blocks in the forward path; must be at least one.</param>
/// <param name="LoopCount">Number of feedback loops; must be between zero and <paramref name="BlockCount"/>.</param>
/// <param name="InterlockingLoopCount">Number of nested feedback loops sharing a downstream path; must be between zero and <paramref name="LoopCount"/>.</param>
// Ustawienia losowania: liczba bloków, pętli i pętli zazębionych.
public sealed record RandomDiagramOptions(int BlockCount = 6, int LoopCount = 3, int InterlockingLoopCount = 2);
