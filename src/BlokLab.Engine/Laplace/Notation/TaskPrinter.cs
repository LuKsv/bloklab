// Biblioteki: tekst, algebra, wzory i równania.
using System.Text;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Prints a differential-equation task back (LWE-011): as a formula (derivatives in the user's notation, primes or
/// d²v/dt²) and as canonical text that <see cref="OdeParser"/> reads into the same model: <c>parse(print(m)) == m</c>.
/// </summary>
// Ładny zapis zadania i tekst kanoniczny; klasa statyczna.
public static class TaskPrinter
{
    /// <summary>The task as a formula: the equation, then its initial conditions at 0⁺ (or 0⁻).</summary>
    // Zadanie jako wzór: równanie i warunki początkowe.
    public static MathNode ToMathNode(OdeTask task)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Równanie w zapisie użytkownika.
        var items = new List<MathNode> { task.Equation.ToMathNode() };
        // Każdy warunek po kolei…
        foreach ((int order, RationalFunction value) in task.Conditions)
        {
            // …przecinek…
            items.Add(new MathNode.Text(", "));
            // …x⁽ᵏ⁾(0⁺) = wartość.
            items.Add(MathNode.EquationOf(
                new MathNode.Evaluated(task.Equation.DerivativeNode(order), new MathNode.OneSided(new MathNode.Number(BigRational.Zero), task.Instant == ConditionInstant.AfterStart)),
                DisplayBuilder.FromRational(value)));
        }

        // Wiersz.
        return MathNode.RowOf(items);
    }

    /// <summary>The task as canonical text, e.g. <c>(1/2)x'' + 2x = 3*t*e^(-t), x(0+) = 1, x'(0+) = 0</c>.</summary>
    // Zadanie jako tekst kanoniczny.
    public static string ToText(OdeTask task)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Równanie.
        LinearOde ode = task.Equation;
        // Tekst.
        var text = new StringBuilder();
        // Lewa strona: pochodne od najwyższej.
        var left = new List<(RationalFunction Coefficient, string Body)>();
        // Od najwyższego rzędu…
        for (int order = ode.Order; order >= 0; order--)
        {
            // …niezerowy współczynnik…
            if (!ode.Coefficients[order].IsZero)
            {
                // …wyraz.
                left.Add((ode.Coefficients[order], Derivative(ode.Unknown, order, ode.Notation)));
            }
        }

        // Całka…
        if (!ode.Integral.IsZero)
        {
            // …wyraz ∫x dt.
            left.Add((ode.Integral, "∫" + ode.Unknown + " dt"));
        }

        // Lewa strona.
        text.Append(Sum(left));
        // Znak równości.
        text.Append(" = ");
        // Prawa strona: wymuszenie i składniki przesunięte.
        List<(RationalFunction Coefficient, string Body)> right = [.. ode.Forcing.Select(term => (term.Coefficient, Body: TimeBody(term))), .. ode.Shifted.Select(input => (input.Coefficient, Body: ShiftedBody(input)))];
        // Pusta prawa strona to 0.
        text.Append(right.Count == 0 ? "0" : Sum(right));
        // Chwila warunków.
        string point = task.Instant == ConditionInstant.AfterStart ? "0+" : "0-";
        // Każdy warunek…
        foreach ((int order, RationalFunction value) in task.Conditions)
        {
            // …x'(0+) = wartość.
            text.Append(", ").Append(ode.Unknown).Append('\'', order).Append('(').Append(point).Append(") = ").Append(Value(value));
        }

        // Wynik.
        return text.ToString();
    }

    // Suma wyrazów ze znakami: „2x' - x”.
    private static string Sum(List<(RationalFunction Coefficient, string Body)> terms)
    {
        // Tekst.
        var text = new StringBuilder();
        // Po kolei…
        for (int i = 0; i < terms.Count; i++)
        {
            // …współczynnik…
            RationalFunction coefficient = terms[i].Coefficient;
            // …ujemna stała…
            bool negative = ParamValue.IsNegative(coefficient);
            // …znak…
            text.Append(i == 0 ? negative ? "-" : "" : negative ? " - " : " + ");
            // …wyraz z modułem współczynnika.
            text.Append(Product(negative ? -coefficient : coefficient, terms[i].Body));
        }

        // Wynik.
        return text.ToString();
    }

    // Współczynnik razy wyraz: „x'”, „3x'”, „(1/2)x”, „(a + 1)*t”.
    private static string Product(RationalFunction coefficient, string body)
    {
        // Brak wyrazu: sama wartość…
        if (body.Length == 0)
        {
            // …liczba albo nawias.
            return Value(coefficient);
        }

        // Jedynka znika…
        if (coefficient == RationalFunction.One)
        {
            // …sam wyraz.
            return body;
        }

        // Współczynnik i wyraz przez „*”.
        return Value(coefficient) + "*" + body;
    }

    // Wartość: liczba całkowita wprost, inna w nawiasie.
    private static string Value(RationalFunction value)
    {
        // Liczba całkowita…
        if (Integer(value) is { } integer)
        {
            // …wprost.
            return integer.ToString();
        }

        // Ułamek albo wyrażenie z parametrami w nawiasie.
        return "(" + value.ToString() + ")";
    }

    // Liczba całkowita, gdy wartość nią jest (bez parametrów); inaczej null.
    private static BigRational? Integer(RationalFunction value)
    {
        // Z parametrami…
        if (!value.Numerator.IsConstant || !value.Denominator.IsConstant)
        {
            // …nie.
            return null;
        }

        // Wartość liczbowa.
        BigRational number = value.Numerator.Evaluate(new Dictionary<Symbol, BigRational>()) / value.Denominator.Evaluate(new Dictionary<Symbol, BigRational>());
        // Całkowita albo nie.
        return number.IsInteger ? number : null;
    }

    // Pochodna niewiadomej: „x''” albo „d^2x/dt^2”.
    private static string Derivative(string unknown, int order, DerivativeNotation notation) => order switch
    {
        // Sama niewiadoma.
        0 => unknown,
        // Leibniz pierwszego rzędu.
        1 when notation == DerivativeNotation.Leibniz => "d" + unknown + "/dt",
        // Leibniz wyższego rzędu.
        _ when notation == DerivativeNotation.Leibniz => $"d^{order}{unknown}/dt^{order}",
        // Primy.
        _ => unknown + new string('\'', order),
    };

    // Funkcja czasu bez współczynnika: „t^2*e^(-t)*sin(3t)”.
    private static string TimeBody(ParamTimeTerm term)
    {
        // Czynniki.
        var factors = new List<string>();
        // Potęga t…
        if (term.Power > 0)
        {
            // …t albo t^n.
            factors.Add(term.Power == 1 ? "t" : $"t^{term.Power}");
        }

        // Wykładnicza…
        if (!term.Rate.IsZero)
        {
            // …e^(at).
            factors.Add("e^(" + Rate(term.Rate) + ")");
        }

        // Sinus albo cosinus…
        if (term.Shape != TimeShape.Plain)
        {
            // …sin(ωt) albo cos(ωt).
            factors.Add((term.Shape == TimeShape.Sine ? "sin(" : "cos(") + Rate(term.Frequency) + ")");
        }

        // Iloczyn.
        return string.Join("*", factors);
    }

    // Wykładnik albo pulsacja razy t: „t”, „-2t”, „(1/2)t”, „(a)t”.
    private static string Rate(RationalFunction rate)
    {
        // Jedynka…
        if (rate == RationalFunction.One)
        {
            // …samo t.
            return "t";
        }

        // Minus jedynka…
        if (rate == -RationalFunction.One)
        {
            // …-t.
            return "-t";
        }

        // Liczba całkowita…
        if (Integer(rate) is { } integer)
        {
            // …wprost.
            return integer.ToString() + "t";
        }

        // Inne w nawiasie.
        return "(" + rate.ToString() + ")t";
    }

    // Skok albo impuls przesunięty: „1(t - 2)”, „δ(t)”.
    private static string ShiftedBody(ShiftedInput input)
    {
        // Argument.
        string argument = input.Delay.IsZero ? "t" : "t - " + input.Delay.ToString();
        // Skok albo impuls.
        return (input.Impulse ? "δ(" : "1(") + argument + ")";
    }
}
