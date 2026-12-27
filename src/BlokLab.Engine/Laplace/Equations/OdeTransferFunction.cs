// Biblioteki: atrybuty analizy null i algebra.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The transfer function of a linear equation at zero initial values (LRR-018): G(s) = X(s)/U(s), with the right side a
/// general input u(t) and its derivatives, e.g. x″ + 4x = u′ + u → G(s) = (s + 1)/(s² + 4).
/// </summary>
// Transmitancja z równania różniczkowego; klasa statyczna.
public static class OdeTransferFunction
{
    /// <summary>G(s) = 1/(aₙsⁿ + … + a₀) of <paramref name="ode"/>, its right side taken as the input u(t).</summary>
    // Transmitancja, gdy całe wymuszenie to u(t).
    public static RationalFunction Of(LinearOde ode)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Jeden przez wielomian charakterystyczny.
        return RationalFunction.One / ParamPolynomial.FromAscending(ode.Coefficients).ToRational();
    }

    /// <summary>
    /// Reads „left = right” with the unknown on the left and only <paramref name="input"/> and its derivatives on the right
    /// (x″ + 3x′ + 2x = 2u′ + u) and gives G(s) = (2s + 1)/(s² + 3s + 2); otherwise a Polish message says what to change.
    /// </summary>
    // Transmitancja z tekstu równania z wejściem u.
    public static bool TryParse(string text, [NotNullWhen(true)] out RationalFunction? transfer, [NotNullWhen(false)] out string? error, string input = "u")
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Na razie nic.
        transfer = null;
        // Strony równania.
        string[] sides = text.Split('=');
        // Nie jedno „=”…
        if (sides.Length != 2 || text.Contains(',', StringComparison.Ordinal))
        {
            // …komunikat.
            error = "Wpisz jedno równanie bez warunków początkowych, np. x'' + 3x' + 2x = u (transmitancja liczy się przy zerowych warunkach).";
            // Porażka.
            return false;
        }

        // Lewa strona jako równanie jednorodne…
        if (!OdeParser.TryParse(sides[0] + " = 0", out OdeTask? left, out var leftError))
        {
            // …nie wyszło.
            error = leftError.Message;
            // Porażka.
            return false;
        }

        // Niewiadoma to wejście…
        if (left.Equation.Unknown == input)
        {
            // …komunikat.
            error = $"Po lewej stronie ma być wyjście (np. x), a {input} to wejście: zostaw je po prawej stronie.";
            // Porażka.
            return false;
        }

        // Prawa strona jako równanie w wejściu; dopisane u′ (odjęte niżej) daje pochodną także samemu u…
        if (!OdeParser.TryParse($"{input}' + ({sides[1]}) = 0", out OdeTask? right, out _) || right.Equation.Unknown != input || !right.Equation.Forcing.IsEmpty || !right.Equation.Shifted.IsEmpty)
        {
            // …komunikat.
            error = $"Po prawej stronie może być tylko wejście {input} i jego pochodne, np. 2{input}' + {input}.";
            // Porażka.
            return false;
        }

        // Licznik: współczynniki wejścia bez dopisanego u′…
        List<RationalFunction> b = [.. right.Equation.Coefficients];
        // u′ się skróciło (prawa strona −u′)…
        if (b.Count < 2)
        {
            // …jego współczynnik to 0.
            b.Add(RationalFunction.Zero);
        }

        // …odejmujemy je.
        b[1] -= RationalFunction.One;
        // Licznik jako funkcja s.
        RationalFunction numerator = ParamPolynomial.FromAscending(b).ToRational();
        // …mianownik: wielomian charakterystyczny.
        RationalFunction denominator = ParamPolynomial.FromAscending(left.Equation.Coefficients).ToRational();
        // Transmitancja.
        transfer = numerator / denominator;
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }
}
