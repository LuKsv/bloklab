// Biblioteki: funkcje wymierne, schemat i Mason.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>The steady-state error caused by a step disturbance: the transfer from the disturbance to the error (or the output), its final value and a verdict.</summary>
/// <param name="InputName">The disturbance.</param>
/// <param name="OutputName">The error or output signal.</param>
/// <param name="Transfer">The transfer function (after substituting the values given in the diagram).</param>
/// <param name="Stable">Whether the closed loop is asymptotically stable; null when a parameter prevents deciding.</param>
/// <param name="Value">The final value for a unit step disturbance: <c>lim s·T(s)/s = T(0)</c>.</param>
/// <param name="Cancelled">Whether the transfer has a zero at the origin, so a constant disturbance is removed completely (an integrator stands between the disturbance and the error).</param>
// Uchyb od zakłócenia: transmitancja, stabilność, wartość ustalona i czy zakłócenie jest kompensowane.
public sealed record DisturbanceError(string InputName, string OutputName, RationalFunction Transfer, bool? Stable, SteadyStateValue Value, bool Cancelled)
{
    /// <summary>Computes the effect of a step disturbance for the pair <paramref name="inputName"/> → <paramref name="outputName"/> of the diagram.</summary>
    /// <exception cref="ArgumentException">There is no such pair, or the system is singular.</exception>
    // Liczy uchyb od zakłócenia ze schematu.
    public static DisturbanceError Of(Diagram diagram, string inputName, string outputName)
    {
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Transmitancja od zakłócenia do wyjścia (błąd, gdy brak pary).
        MasonResult? result = MasonSolver.SolveAll(diagram).FirstOrDefault(r => r.InputName == inputName && r.OutputName == outputName)
            ?? throw new ArgumentException($"W schemacie nie ma pary {outputName}/{inputName}.", nameof(inputName));
        // Wynik po podstawieniu albo ogólny (błąd, gdy osobliwy).
        RationalFunction transfer = result.ValueSubstitutedResult ?? result.Result
            ?? throw new ArgumentException("Układ jest osobliwy: nie da się wyznaczyć transmitancji.", nameof(inputName));
        // Liczymy z transmitancji.
        return Of(inputName, outputName, transfer);
    }

    /// <summary>Computes the effect of a step disturbance from the transfer function itself.</summary>
    // Liczy uchyb od zakłócenia z transmitancji.
    public static DisturbanceError Of(string inputName, string outputName, RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Stabilność.
        bool? stable = SteadyStateError.IsStable(transfer);
        // Niestabilny: brak wartości, inaczej twierdzenie o wartości końcowej dla skoku.
        SteadyStateValue value = stable == false
            ? new SteadyStateValue(SteadyStateKind.None)
            : SteadyStateError.ByFinalValue(transfer, TestSignal.Step);
        // Zakłócenie skompensowane, gdy wartość ustalona to zero.
        bool cancelled = stable != false && value is { Kind: SteadyStateKind.Finite, Value.IsZero: true };
        // Wynik.
        return new DisturbanceError(inputName, outputName, transfer, stable, value, cancelled);
    }
}
