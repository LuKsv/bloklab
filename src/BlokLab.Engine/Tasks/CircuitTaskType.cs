using BlokLab.Engine.Circuits;

namespace BlokLab.Engine.Tasks;

/// <summary>Transfer function of a voltage divider built of resistors, inductors and capacitors, by operator impedances.</summary>
public sealed class CircuitTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "obwody";

    /// <inheritdoc/>
    public string Name => "Obwody RLC";

    /// <inheritdoc/>
    public string Description => "Transmitancja U_wy/U_we dzielnika z rezystorów, cewek i kondensatorów: impedancje operatorowe, połączenia szeregowe (+) i równoległe (||).";

    /// <inheritdoc/>
    public string IconName => "circuit";

    /// <inheritdoc/>
    public string Route => "/obwody";

    /// <inheritdoc/>
    public string Example => "szeregowo: R1 + L1\npoprzecznie: C1\nR1 = 2\nL1 = 1\nC1 = 1\n";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (string.IsNullOrWhiteSpace(input))
        {
            return TaskResult.Failure(["Wpisz oba ramiona dzielnika, na przykład „szeregowo: R1” i „poprzecznie: C1”, oraz wartości elementów."]);
        }

        DividerCircuit? circuit = CircuitParser.Parse(input, out string? error);
        if (circuit is null)
        {
            return TaskResult.Failure([error!]);
        }

        try
        {
            List<BlokLab.Engine.Solutions.Solution> solutions = [VoltageDividerExplainer.Explain(circuit.Series, circuit.Shunt)];
            try
            {
                solutions.Add(NodalExplainer.Explain(circuit));
            }
            catch (ArgumentException)
            {
                // Too many nodes for the second method: the impedance solution is still complete.
            }

            return new TaskResult(solutions);
        }
        catch (ArgumentException exception)
        {
            return TaskResult.Failure([exception.Message]);
        }
    }
}
