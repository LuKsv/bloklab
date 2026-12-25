// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Engine.Circuits;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>Transfer function of a voltage divider built of resistors, inductors and capacitors, by operator impedances.</summary>
// Typ zadania: obwody RLC. Implementuje interfejs ITaskType.
public sealed class CircuitTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "obwody";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Obwody RLC";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Transmitancja U_wy/U_we dzielnika z rezystorów, cewek i kondensatorów: impedancje operatorowe, połączenia szeregowe (+) i równoległe (||).";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "circuit";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/obwody";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "szeregowo: R1 + L1\npoprzecznie: C1\nR1 = 2\nL1 = 1\nC1 = 1\n";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Pusty tekst.
        if (string.IsNullOrWhiteSpace(input))
        {
            // Komunikat z przykładem.
            return TaskResult.Failure(["Wpisz oba ramiona dzielnika, na przykład „szeregowo: R1” i „poprzecznie: C1”, oraz wartości elementów."]);
        }

        // Parsujemy obwód.
        DividerCircuit? circuit = CircuitParser.Parse(input, out string? error);
        // Błędny zapis.
        if (circuit is null)
        {
            // Komunikat parsera.
            return TaskResult.Failure([error!]);
        }

        // Liczenie może się nie udać.
        try
        {
            // Dzielnik impedancji.
            List<BlokLab.Engine.Solutions.Solution> solutions = [VoltageDividerExplainer.Explain(circuit.Series, circuit.Shunt)];
            // Druga metoda może się nie udać.
            try
            {
                // Metoda węzłowa.
                solutions.Add(NodalExplainer.Explain(circuit));
            }
            // Za dużo węzłów.
            catch (ArgumentException)
            {
                // Too many nodes for the second method: the impedance solution is still complete.
            }

            // Wynik.
            return new TaskResult(solutions);
        }
        // Błąd obwodu.
        catch (ArgumentException exception)
        {
            // Komunikat.
            return TaskResult.Failure([exception.Message]);
        }
    }
}
