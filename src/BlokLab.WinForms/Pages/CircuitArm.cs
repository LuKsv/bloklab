namespace BlokLab.WinForms.Pages;

/// <summary>An arm of the voltage divider in the „Obwody” window.</summary>
public enum CircuitArm
{
    /// <summary>The arm in series with the source (Z₁).</summary>
    Series,

    /// <summary>The arm across the output (Z₂).</summary>
    Shunt,
}
