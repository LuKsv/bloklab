// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>One block of a diagram in the state-space model: its transfer function and where its state variables sit.</summary>
/// <param name="Name">Name of the block in the diagram (for example G1).</param>
/// <param name="Transfer">The transfer function of the block with the diagram values substituted.</param>
/// <param name="FirstState">Index of the block's first state variable in the whole model, or -1 when the block has no states (a pure gain).</param>
/// <param name="Order">Number of state variables of the block (the degree of its denominator).</param>
// Blok w równaniach stanu: nazwa, transmitancja, pierwszy stan i rząd.
public sealed record StateBlock(string Name, RationalFunction Transfer, int FirstState, int Order);
