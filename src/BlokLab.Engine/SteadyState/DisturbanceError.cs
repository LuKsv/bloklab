using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.SteadyState;

/// <summary>The steady-state error caused by a step disturbance: the transfer from the disturbance to the error (or the output), its final value and a verdict.</summary>
/// <param name="InputName">The disturbance.</param>
/// <param name="OutputName">The error or output signal.</param>
/// <param name="Transfer">The transfer function (after substituting the values given in the diagram).</param>
/// <param name="Stable">Whether the closed loop is asymptotically stable; null when a parameter prevents deciding.</param>
/// <param name="Value">The final value for a unit step disturbance: <c>lim s·T(s)/s = T(0)</c>.</param>
/// <param name="Cancelled">Whether the transfer has a zero at the origin, so a constant disturbance is removed completely (an integrator stands between the disturbance and the error).</param>
public sealed record DisturbanceError(string InputName, string OutputName, RationalFunction Transfer, bool? Stable, SteadyStateValue Value, bool Cancelled)
{
    /// <summary>Computes the effect of a step disturbance for the pair <paramref name="inputName"/> → <paramref name="outputName"/> of the diagram.</summary>
    /// <exception cref="ArgumentException">There is no such pair, or the system is singular.</exception>
    public static DisturbanceError Of(Diagram diagram, string inputName, string outputName)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        MasonResult? result = MasonSolver.SolveAll(diagram).FirstOrDefault(r => r.InputName == inputName && r.OutputName == outputName)
            ?? throw new ArgumentException($"W schemacie nie ma pary {outputName}/{inputName}.", nameof(inputName));
        RationalFunction transfer = result.ValueSubstitutedResult ?? result.Result
            ?? throw new ArgumentException("Układ jest osobliwy: nie da się wyznaczyć transmitancji.", nameof(inputName));
        return Of(inputName, outputName, transfer);
    }

    /// <summary>Computes the effect of a step disturbance from the transfer function itself.</summary>
    public static DisturbanceError Of(string inputName, string outputName, RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        bool? stable = SteadyStateError.IsStable(transfer);
        SteadyStateValue value = stable == false
            ? new SteadyStateValue(SteadyStateKind.None)
            : SteadyStateError.ByFinalValue(transfer, TestSignal.Step);
        bool cancelled = stable != false && value is { Kind: SteadyStateKind.Finite, Value.IsZero: true };
        return new DisturbanceError(inputName, outputName, transfer, stable, value, cancelled);
    }
}
