namespace BlokLab.Engine.Circuits;

/// <summary>A voltage divider: the series arm and the shunt arm across which the output voltage is taken.</summary>
/// <param name="Series">The arm in series with the source (Z₁).</param>
/// <param name="Shunt">The arm across the output (Z₂).</param>
public sealed record DividerCircuit(CircuitElement Series, CircuitElement Shunt);
