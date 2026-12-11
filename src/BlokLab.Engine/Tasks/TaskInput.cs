using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tasks;

/// <summary>Reads a function of <c>s</c> typed by the student, turning a mistake into a Polish message.</summary>
internal static class TaskInput
{
    /// <summary>The function, or null with the message in <paramref name="error"/>.</summary>
    public static RationalFunction? Function(string input, out string? error)
    {
        error = null;
        ArgumentNullException.ThrowIfNull(input);
        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Wpisz funkcję zmiennej s, na przykład 1/(s*(s+1)).";
            return null;
        }

        try
        {
            RationalFunction function = BlockValues.Parse(input.Trim());
            if (function.Variables.Any(symbol => symbol != Symbol.S))
            {
                error = "W tym zadaniu wpisz funkcję samej zmiennej s, bez parametrów (liczby zamiast liter).";
                return null;
            }

            return function;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException or InvalidOperationException)
        {
            error = exception.Message;
            return null;
        }
    }
}
