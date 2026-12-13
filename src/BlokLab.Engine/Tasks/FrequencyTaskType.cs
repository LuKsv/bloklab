using BlokLab.Algebra;
using BlokLab.Engine.Frequency;

namespace BlokLab.Engine.Tasks;

/// <summary>Frequency characteristics of an open loop: asymptotic Bode magnitude, stability margins and the Nyquist criterion.</summary>
public sealed class FrequencyTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "czestotliwosc";

    /// <inheritdoc/>
    public string Name => "Charakterystyki częstotliwościowe";

    /// <inheritdoc/>
    public string Description => "Asymptoty wykresu Bodego, zapas fazy i modułu oraz kryterium Nyquista dla toru otwartego (wpisz transmitancję toru otwartego).";

    /// <inheritdoc/>
    public string IconName => "bode";

    /// <inheritdoc/>
    public string Route => "/czestotliwosc";

    /// <inheritdoc/>
    public string Example => "1/(s*(s+1)*(s+2))";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        RationalFunction? openLoop = TaskInput.Function(input, out string? error);
        if (openLoop is null)
        {
            return TaskResult.Failure([error!]);
        }

        if (openLoop.IsZero)
        {
            return TaskResult.Failure(["Transmitancja równa zero nie ma charakterystyk częstotliwościowych. Wpisz niezerową funkcję zmiennej s."]);
        }

        return new TaskResult([BodeAsymptotesExplainer.Explain(openLoop), StabilityMarginsExplainer.Explain(openLoop)]);
    }
}
