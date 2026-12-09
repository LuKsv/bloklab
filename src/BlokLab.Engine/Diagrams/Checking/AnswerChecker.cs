using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>
/// Checks the student's final answer, for example <c>Y/U = G1*G2/(1 + G1*G2*H1)</c>: every equivalent form is correct
/// (docs/UX.md §5). A wrong answer is compared part by part (numerator, denominator Δ) and matched against the typical
/// mistakes of Mason's formula (docs/MATH.md §10).
/// </summary>
public static class AnswerChecker
{
    /// <summary>Checks <paramref name="answer"/> against the transfer from <paramref name="input"/> to <paramref name="output"/>.</summary>
    /// <param name="diagram">The task.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    /// <param name="answer">The answer as typed; anything up to the last "=" (such as "Y/U =") is ignored.</param>
    public static AnswerCheck Check(Diagram diagram, string input, string output, string answer)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(answer);
        string text = answer[(answer.LastIndexOf('=') + 1)..].Trim();
        if (text.Length == 0)
        {
            return new AnswerCheck(AnswerVerdict.Unreadable, AnswerMistake.None, "Wpisz odpowiedź, np. Y/U = G1/(1 + G1*H1).", null, null, null);
        }

        RationalFunction given;
        try
        {
            given = BlockValues.Parse(text);
        }
        catch (FormatException exception)
        {
            return new AnswerCheck(AnswerVerdict.Unreadable, AnswerMistake.None, "Nie rozumiem tej odpowiedzi: " + exception.Message, "Sprawdź nawiasy i znaki działań.", null, null);
        }

        MasonResult mason = MasonSolver.Solve(diagram, input, output);
        if (mason.Result is null)
        {
            return new AnswerCheck(AnswerVerdict.Wrong, AnswerMistake.None, "Układ jest osobliwy, więc transmitancja nie istnieje.", null, null, null);
        }

        if (given.Equals(mason.Result) || given.Equals(mason.ValueSubstitutedResult))
        {
            return new AnswerCheck(AnswerVerdict.Correct, AnswerMistake.None, "✓ Odpowiedź jest poprawna (każda równoważna postać jest dobra).", null, null, null);
        }

        bool numerator = given.Numerator.Equals(mason.Result.Numerator);
        bool denominator = given.Denominator.Equals(mason.Result.Denominator);
        (AnswerMistake mistake, string? hint) = Explain(mason, given);
        string where = (numerator, denominator) switch
        {
            (true, false) => "Licznik się zgadza, mianownik (Δ) nie.",
            (false, true) => "Mianownik (Δ) się zgadza, licznik nie.",
            _ => "Nie zgadzają się ani licznik, ani mianownik.",
        };
        return new AnswerCheck(AnswerVerdict.Wrong, mistake, "✗ Odpowiedź jest błędna. " + where, hint, numerator, denominator);
    }

    private static (AnswerMistake Mistake, string? Hint) Explain(MasonResult mason, RationalFunction given)
    {
        Polynomial trueDelta = mason.Delta.Polynomial;
        Polynomial loopSum = Polynomial.Zero;
        foreach (SignalFlowLoop loop in mason.Loops)
        {
            loopSum += Polynomial.FromTerms([(loop.Gain, loop.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
        }

        if (!mason.NonTouching.IsEmpty && Matches(given, MasonNumerator(mason), Polynomial.One - loopSum))
        {
            return (AnswerMistake.MissingNonTouchingLoops, "W Δ brakuje iloczynów pętli niestykających się (Δ = 1 − ΣL + Σ L·L′ − …).");
        }

        Polynomial noCofactors = Polynomial.Zero;
        for (int index = 0; index < mason.Paths.Length; index++)
        {
            ForwardPath path = mason.Paths[index];
            noCofactors += Polynomial.FromTerms([(path.Gain, path.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
        }

        if (mason.DeltaK.Any(cofactor => !cofactor.Polynomial.Equals(Polynomial.One)) && Matches(given, noCofactors, trueDelta))
        {
            return (AnswerMistake.WrongPathCofactor, "Przyjęto Δk = 1 dla ścieżki, która nie dotyka wszystkich pętli: policz Δk bez pętli dotykających tej ścieżki.");
        }

        if (!mason.Loops.IsEmpty && Matches(given, MasonNumerator(mason), Polynomial.One + loopSum))
        {
            return (AnswerMistake.WrongFeedbackSign, "Zły znak sprzężenia: przy sprzężeniu ujemnym mianownik to 1 + GH, przy dodatnim 1 − GH.");
        }

        return (AnswerMistake.Unknown, "Porównaj ścieżki, pętle i Δ ze wzorem Masona w zakładce „Mason”.");
    }

    // The numerator of the transfer before cancelling common factors: the sum of P_k·Δ_k.
    private static Polynomial MasonNumerator(MasonResult mason)
    {
        Polynomial numerator = Polynomial.Zero;
        for (int index = 0; index < mason.Paths.Length; index++)
        {
            ForwardPath path = mason.Paths[index];
            Polynomial gain = Polynomial.FromTerms([(path.Gain, path.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
            numerator += gain * mason.DeltaK[index].Polynomial;
        }

        return numerator;
    }

    private static bool Matches(RationalFunction given, Polynomial numerator, Polynomial denominator) =>
        !denominator.IsZero && given.Equals(new RationalFunction(numerator, denominator));
}
