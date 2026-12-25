// Przestrzenie nazw algebry i grafu sygnałów.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>
/// Checks the student's final answer, for example <c>Y/U = G1*G2/(1 + G1*G2*H1)</c>: every equivalent form is correct
/// (docs/UX.md §5). A wrong answer is compared part by part (numerator, denominator Δ) and matched against the typical
/// mistakes of Mason's formula (docs/MATH.md §10).
/// </summary>
// Sprawdzanie odpowiedzi studenta (transmitancji) i opis błędu; klasa statyczna.
public static class AnswerChecker
{
    /// <summary>Checks <paramref name="answer"/> against the transfer from <paramref name="input"/> to <paramref name="output"/>.</summary>
    /// <param name="diagram">The task.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    /// <param name="answer">The answer as typed; anything up to the last "=" (such as "Y/U =") is ignored.</param>
    // Sprawdza odpowiedź.
    public static AnswerCheck Check(Diagram diagram, string input, string output, string answer)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Odpowiedź nie może być null.
        ArgumentNullException.ThrowIfNull(answer);
        // Tekst po ostatnim „=”.
        string text = answer[(answer.LastIndexOf('=') + 1)..].Trim();
        // Pusty…
        if (text.Length == 0)
        {
            // …nieczytelna.
            return new AnswerCheck(AnswerVerdict.Unreadable, AnswerMistake.None, "Wpisz odpowiedź, np. Y/U = G1/(1 + G1*H1).", null, null, null);
        }

        // Odpowiedź jako funkcja wymierna.
        RationalFunction given;
        // Próbujemy…
        try
        {
            // …czytać.
            given = BlockValues.Parse(text);
        }
        // Błąd składni…
        catch (FormatException exception)
        {
            // …nieczytelna.
            return new AnswerCheck(AnswerVerdict.Unreadable, AnswerMistake.None, "Nie rozumiem tej odpowiedzi: " + exception.Message, "Sprawdź nawiasy i znaki działań.", null, null);
        }

        // Wzór Masona.
        MasonResult mason = MasonSolver.Solve(diagram, input, output);
        // Osobliwy…
        if (mason.Result is null)
        {
            // …zła.
            return new AnswerCheck(AnswerVerdict.Wrong, AnswerMistake.None, "Układ jest osobliwy, więc transmitancja nie istnieje.", null, null, null);
        }

        // Równa wynikowi…
        if (given.Equals(mason.Result) || given.Equals(mason.ValueSubstitutedResult))
        {
            // …dobra.
            return new AnswerCheck(AnswerVerdict.Correct, AnswerMistake.None, "✓ Odpowiedź jest poprawna (każda równoważna postać jest dobra).", null, null, null);
        }

        // Czy licznik się zgadza.
        bool numerator = given.Numerator.Equals(mason.Result.Numerator);
        // Czy mianownik się zgadza.
        bool denominator = given.Denominator.Equals(mason.Result.Denominator);
        // Opis błędu.
        (AnswerMistake mistake, string? hint) = Explain(mason, given);
        // Gdzie błąd.
        string where = (numerator, denominator) switch
        {
            // Licznik dobry.
            (true, false) => "Licznik się zgadza, mianownik (Δ) nie.",
            // Mianownik dobry.
            (false, true) => "Mianownik (Δ) się zgadza, licznik nie.",
            // Oba złe.
            _ => "Nie zgadzają się ani licznik, ani mianownik.",
        };
        // Zła.
        return new AnswerCheck(AnswerVerdict.Wrong, mistake, "✗ Odpowiedź jest błędna. " + where, hint, numerator, denominator);
    }

    // Rozpoznaje typowy błąd.
    private static (AnswerMistake Mistake, string? Hint) Explain(MasonResult mason, RationalFunction given)
    {
        // Prawdziwe Δ.
        Polynomial trueDelta = mason.Delta.Polynomial;
        // Suma pętli.
        Polynomial loopSum = Polynomial.Zero;
        // Dla każdej pętli…
        foreach (SignalFlowLoop loop in mason.Loops)
        {
            // …dodajemy z jej znakiem.
            loopSum += Polynomial.FromTerms([(loop.Gain, loop.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
        }

        // Bez pętli nie stykających się…
        if (!mason.NonTouching.IsEmpty && Matches(given, MasonNumerator(mason), Polynomial.One - loopSum))
        {
            // …ten błąd.
            return (AnswerMistake.MissingNonTouchingLoops, "W Δ brakuje iloczynów pętli niestykających się (Δ = 1 − ΣL + Σ L·L′ − …).");
        }

        // Licznik bez Δk.
        Polynomial noCofactors = Polynomial.Zero;
        // Dla każdej ścieżki…
        for (int index = 0; index < mason.Paths.Length; index++)
        {
            // …ścieżka…
            ForwardPath path = mason.Paths[index];
            // …dodajemy.
            noCofactors += Polynomial.FromTerms([(path.Gain, path.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
        }

        // Δk = 1 zamiast prawdziwego…
        if (mason.DeltaK.Any(cofactor => !cofactor.Polynomial.Equals(Polynomial.One)) && Matches(given, noCofactors, trueDelta))
        {
            // …ten błąd.
            return (AnswerMistake.WrongPathCofactor, "Przyjęto Δk = 1 dla ścieżki, która nie dotyka wszystkich pętli: policz Δk bez pętli dotykających tej ścieżki.");
        }

        // Zły znak sprzężenia…
        if (!mason.Loops.IsEmpty && Matches(given, MasonNumerator(mason), Polynomial.One + loopSum))
        {
            // …ten błąd.
            return (AnswerMistake.WrongFeedbackSign, "Zły znak sprzężenia: przy sprzężeniu ujemnym mianownik to 1 + GH, przy dodatnim 1 − GH.");
        }

        // Nieznany.
        return (AnswerMistake.Unknown, "Porównaj ścieżki, pętle i Δ ze wzorem Masona w zakładce „Mason”.");
    }

    // The numerator of the transfer before cancelling common factors: the sum of P_k·Δ_k.
    private static Polynomial MasonNumerator(MasonResult mason)
    {
        // Licznik.
        Polynomial numerator = Polynomial.Zero;
        // Dla każdej ścieżki…
        for (int index = 0; index < mason.Paths.Length; index++)
        {
            // …ścieżka…
            ForwardPath path = mason.Paths[index];
            // …wzmocnienie ze znakiem…
            Polynomial gain = Polynomial.FromTerms([(path.Gain, path.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
            // …P_k·Δ_k.
            numerator += gain * mason.DeltaK[index].Polynomial;
        }

        // Licznik.
        return numerator;
    }

    // Czy odpowiedź równa danemu ułamkowi.
    private static bool Matches(RationalFunction given, Polynomial numerator, Polynomial denominator) =>
        !denominator.IsZero && given.Equals(new RationalFunction(numerator, denominator));
}
