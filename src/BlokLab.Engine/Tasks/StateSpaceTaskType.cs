using BlokLab.Algebra;
using BlokLab.Engine.StateSpace;

namespace BlokLab.Engine.Tasks;

/// <summary>
/// State equations: matrices A, B, C, D → transfer function G(s) = C(sI − A)⁻¹B + D,
/// or a transfer function → the controllable and observable canonical forms.
/// </summary>
public sealed class StateSpaceTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "stan";

    /// <inheritdoc/>
    public string Name => "Równania stanu";

    /// <inheritdoc/>
    public string Description => "Z macierzy A, B, C, D do transmitancji (wiersze macierzy oddziel średnikiem) albo z transmitancji do postaci kanonicznych.";

    /// <inheritdoc/>
    public string IconName => "state";

    /// <inheritdoc/>
    public string Route => "/stan";

    /// <inheritdoc/>
    public string Example => "A = [0 1; -2 -3]\nB = [0; 1]\nC = [1 0]\nD = [0]\n";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (StateSpaceInput.LooksLikeMatrices(input))
        {
            StateSpaceModel? model = StateSpaceInput.ParseModel(input, out string? error);
            return model is null ? TaskResult.Failure([error!]) : new TaskResult([StateSpaceExplainer.Explain(model)]);
        }

        RationalFunction? transfer = TaskInput.Function(input, out string? message);
        if (transfer is null)
        {
            return TaskResult.Failure([string.IsNullOrWhiteSpace(input)
                ? "Wpisz macierze, na przykład A = [0 1; -2 -3], B = [0; 1], C = [1 0], albo transmitancję, na przykład 1/(s^2+3*s+2)."
                : message!]);
        }

        try
        {
            return new TaskResult([
                CanonicalFormsExplainer.Explain(transfer, CanonicalForm.Controllable),
                CanonicalFormsExplainer.Explain(transfer, CanonicalForm.Observable)]);
        }
        catch (ArgumentException exception)
        {
            return TaskResult.Failure([exception.Message]);
        }
    }
}
