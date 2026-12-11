namespace BlokLab.Engine.Laplace;

/// <summary>The input signal of a response: its transform is 1, 1/s or 1/s².</summary>
public enum ResponseInput
{
    /// <summary>Unit impulse δ(t), U(s) = 1.</summary>
    Impulse,

    /// <summary>Unit step 1(t), U(s) = 1/s.</summary>
    Step,

    /// <summary>Unit ramp t, U(s) = 1/s².</summary>
    Ramp,
}
