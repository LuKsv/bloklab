// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Algebra;
using BlokLab.Engine.StateSpace;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>
/// State equations: matrices A, B, C, D → transfer function G(s) = C(sI − A)⁻¹B + D,
/// or a transfer function → the controllable and observable canonical forms.
/// </summary>
// Typ zadania: równania stanu. Implementuje interfejs ITaskType.
public sealed class StateSpaceTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "stan";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Równania stanu";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Z macierzy A, B, C, D do transmitancji (wiersze macierzy oddziel średnikiem) albo z transmitancji do postaci kanonicznych.";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "state";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/stan";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "A = [0 1; -2 -3]\nB = [0; 1]\nC = [1 0]\nD = [0]\n";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Wpisano macierze.
        if (StateSpaceInput.LooksLikeMatrices(input))
        {
            // Model z macierzy.
            StateSpaceModel? model = StateSpaceInput.ParseModel(input, out string? error);
            // Błąd albo transmitancja z modelu.
            return model is null ? TaskResult.Failure([error!]) : new TaskResult([StateSpaceExplainer.Explain(model)]);
        }

        // Inaczej transmitancja.
        RationalFunction? transfer = TaskInput.Function(input, out string? message);
        // Błędny zapis.
        if (transfer is null)
        {
            // Komunikat (z przykładem, gdy pusto).
            return TaskResult.Failure([string.IsNullOrWhiteSpace(input)
                ? "Wpisz macierze, na przykład A = [0 1; -2 -3], B = [0; 1], C = [1 0], albo transmitancję, na przykład 1/(s^2+3*s+2)."
                : message!]);
        }

        // Postacie kanoniczne mogą się nie udać.
        try
        {
            // Postać sterowalna i obserwowalna.
            return new TaskResult([
                CanonicalFormsExplainer.Explain(transfer, CanonicalForm.Controllable),
                CanonicalFormsExplainer.Explain(transfer, CanonicalForm.Observable)]);
        }
        // Błąd.
        catch (ArgumentException exception)
        {
            // Komunikat.
            return TaskResult.Failure([exception.Message]);
        }
    }
}
