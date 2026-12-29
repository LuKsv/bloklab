// Atrybuty null, wyrażenia regularne; potem algebra, równania, transformata odwrotna, typowe błędy i zapis zadań.
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Mistakes;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>
/// „Sprawdź mój krok” (LDZ-023): an intermediate result typed by the student (X(s) after the transform of both sides, the
/// partial fractions, the form after completing the square) compared exactly with the step of the program's solution. The
/// answer is „dobrze” or the difference (a typical mistake of LRR-021, the fraction that is wrong), never the next step.
/// </summary>
// Sprawdzanie wyniku pośredniego studenta (klasa statyczna).
public static partial class LaplaceStepChecker
{
    // Przykład zapisu w komunikatach.
    private const string Example = "Wpisz np. X(s) = (s + 3)/((s + 1)(s + 2)) albo 2/(s + 1) - 1/(s + 2).";

    /// <summary>Checks <paramref name="typed"/> as the step <paramref name="kind"/> of <paramref name="task"/>.</summary>
    // Sprawdza krok.
    public static LaplaceStepCheck Check(GeneratedLaplaceTask task, LaplaceStepKind kind, string typed)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(typed);
        // Funkcja s zadania (F(s) bez opóźnienia albo X(s)) i zadanie równania.
        if (!TryFunctionOf(task, out RationalFunction? function, out OdeTask? ode))
        {
            // Błąd programu: zadanie z generatora zawsze się rozwiązuje.
            throw new InvalidOperationException($"The task {task.Text} has no transform.");
        }

        // Pusto…
        if (string.IsNullOrWhiteSpace(typed))
        {
            // …co wpisać.
            return Unreadable("Wpisz wynik kroku. " + Example);
        }

        // Składniki wpisanej sumy…
        if (!TryTerms(typed, out List<(string Text, RationalFunction Value)>? terms, out string? error))
        {
            // …nieczytelne.
            return Unreadable($"Nie rozumiem zapisu kroku: {error} {Example}");
        }

        // Suma.
        RationalFunction sum = terms.Aggregate(RationalFunction.Zero, (total, term) => total + term.Value);
        // Według rodzaju.
        return kind switch
        {
            // X(s).
            LaplaceStepKind.Transform => CheckTransform(ode, function, sum),
            // Rozkład i dopełnienie.
            _ => CheckFractions(function, terms, sum, kind == LaplaceStepKind.CompletedSquare),
        };
    }

    // X(s): równe, typowy błąd z LRR-021 albo ogólna rada.
    private static LaplaceStepCheck CheckTransform(OdeTask? ode, RationalFunction function, RationalFunction typed)
    {
        // Zadanie z F(s)…
        if (ode is null)
        {
            // …X(s) nie ma czego liczyć.
            return new LaplaceStepCheck(LaplaceAnswerVerdict.Wrong, "W tym zadaniu F(s) jest dane: sprawdź rozkład na ułamki proste albo dopełnienie do kwadratu.");
        }

        // Równe…
        if ((typed - function).IsZero)
        {
            // …dobrze.
            return Correct("Dobrze: X(s) się zgadza.");
        }

        // Typowy błąd, który daje dokładnie to X(s).
        foreach ((MistakeKind kind, RationalFunction candidate) in MistakeDiagnosis.TransformCandidates(ode, function))
        {
            // Pasuje…
            if (!(candidate - function).IsZero && (candidate - typed).IsZero)
            {
                // …opis błędu.
                return Wrong(MistakeDiagnosis.Describe(kind));
            }
        }

        // Inny błąd.
        return Wrong("X(s) różni się od poprawnego. Sprawdź transformatę każdej pochodnej z warunkami (W5) i prawej strony (tablica), potem wyznacz X(s).");
    }

    // Rozkład: suma, ułamki z czynnikami mianownika, liczniki; przy dopełnieniu także postać (s − σ)² + ω².
    private static LaplaceStepCheck CheckFractions(RationalFunction function, List<(string Text, RationalFunction Value)> terms, RationalFunction sum, bool square)
    {
        // Poprawne ułamki proste programu.
        List<RationalFunction> parts = Parts(function);
        // Każdy wpisany ułamek…
        foreach ((string text, RationalFunction value) in terms)
        {
            // …stała (część całkowita) pomijana…
            if (value.Denominator.IsConstant)
            {
                // …dalej.
                continue;
            }

            // …jego mianownik musi być potęgą czynnika mianownika F(s)…
            if (!parts.Any(part => Proportional(part.Denominator, value.Denominator)))
            {
                // …czynnik z przeciwnym znakiem bieguna…
                if (parts.Any(part => Proportional(part.Denominator, Mirror(value.Denominator))))
                {
                    // …zły znak.
                    return Wrong($"Ułamek {text}: {MistakeDiagnosis.Describe(MistakeKind.PoleSign)}");
                }

                // …inny mianownik.
                return Wrong($"Ułamek {text} nie jest ułamkiem prostym tej funkcji: w mianowniku ma stać jeden czynnik mianownika (albo jego potęga).");
            }

            // …przy dopełnieniu trójmian w postaci (s − σ)² + ω².
            if (square && value.Denominator.Terms.Any(term => term.Monomial.Degree >= 2) && !SquareForm().IsMatch(text))
            {
                // …dopełnienie nie zapisane.
                return Wrong($"Ułamek {text}: zapisz trójmian w postaci (s − σ)² + ω², np. (s + 1)^2 + 4.");
            }
        }

        // Ta sama funkcja…
        if ((sum - function).IsZero)
        {
            // …i każdy ułamek prosty: dobrze.
            return Correct(square ? "Dobrze: postać po dopełnieniu do kwadratu się zgadza." : "Dobrze: rozkład na ułamki proste się zgadza.");
        }

        // Ułamek (albo kilka o tym samym mianowniku) z błędnym licznikiem.
        foreach (IGrouping<Polynomial, (string Text, RationalFunction Value)> group in terms.Where(term => !term.Value.Denominator.IsConstant).GroupBy(term => Monic(term.Value.Denominator)))
        {
            // Poprawne ułamki z tym mianownikiem.
            RationalFunction expected = parts.Where(part => Proportional(part.Denominator, group.Key)).Aggregate(RationalFunction.Zero, (total, part) => total + part);
            // Wpisane.
            RationalFunction given = group.Aggregate(RationalFunction.Zero, (total, term) => total + term.Value);
            // Różne…
            if (!(expected - given).IsZero)
            {
                // …wskazujemy ułamek, bez wartości.
                return Wrong($"Ułamek {group.First().Text} ma zły licznik. Sprawdź jego stałą (residuum albo porównanie współczynników).");
            }
        }

        // Brakujący ułamek.
        return Wrong("Suma ułamków nie daje tej funkcji: brakuje ułamka przy którymś czynniku mianownika (przy potędze czynnika potrzebny jest ułamek dla każdej niższej potęgi).");
    }

    // Ułamki proste programu (razy stała wyciągnięta przed ułamek).
    private static List<RationalFunction> Parts(RationalFunction function)
    {
        // Przygotowanie i porównanie współczynników…
        if (InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out _) && !prepared.Numerator.IsZero
            && CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out var parts))
        {
            // …ułamki razy stała.
            return [.. parts.Value.Select(part => part.ToRationalFunction() * RationalFunction.Constant(prepared.Constant)).Where(part => !part.IsZero)];
        }

        // Brak rozkładu.
        return [];
    }

    // Wielomiany proporcjonalne (ten sam po podzieleniu przez współczynnik wiodący).
    private static bool Proportional(Polynomial left, Polynomial right) => Monic(left) == Monic(right);

    // Wielomian unormowany (względem s).
    private static Polynomial Monic(Polynomial polynomial)
    {
        // Współczynnik wiodący.
        BigRational lead = polynomial.LeadingCoefficient(Symbol.S).Evaluate(new Dictionary<Symbol, BigRational>());
        // Podzielony.
        return lead.IsZero ? polynomial : polynomial * (BigRational.One / lead);
    }

    // p(−s): bieguny z przeciwnym znakiem.
    private static Polynomial Mirror(Polynomial polynomial) => polynomial.Substitute(Symbol.S, -Polynomial.Of(Symbol.S));

    // F(s) zadania (bez opóźnienia) albo X(s) równania.
    private static bool TryFunctionOf(GeneratedLaplaceTask task, [NotNullWhen(true)] out RationalFunction? function, out OdeTask? ode)
    {
        // Na razie brak.
        (function, ode) = (null, null);
        // Oryginał…
        if (task.Kind == GeneratedTaskKind.Original)
        {
            // …F(s) z tekstu.
            if (TaskSFunctionParser.TryParse(task.Text, out SFunctionTask? image, out _))
            {
                // Funkcja bez e^(−τs).
                function = image.Function;
            }

            // Wynik.
            return function is not null;
        }

        // Równanie i jego X(s).
        if (OdeParser.TryParse(task.Text, out ode, out _) && OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out OdeSolution? solution, out _))
        {
            // X(s).
            function = solution.Transform;
        }

        // Wynik.
        return function is not null;
    }

    // Składniki sumy na najwyższym poziomie nawiasów, każdy jako funkcja s.
    private static bool TryTerms(string typed, [NotNullWhen(true)] out List<(string Text, RationalFunction Value)>? terms, [NotNullWhen(false)] out string? error)
    {
        // Prawa strona „X(s) = …”.
        int equals = typed.IndexOf('=', StringComparison.Ordinal);
        // Sam zapis.
        string text = (equals >= 0 ? typed[(equals + 1)..] : typed).Replace('−', '-');
        // Wynik.
        terms = [];
        // Głębokość nawiasów i początek składnika.
        (int depth, int from) = (0, 0);
        // Każdy znak (i znak końca)…
        for (int i = 0; i <= text.Length; i++)
        {
            // …znak…
            char c = i < text.Length ? text[i] : '+';
            // …nawiasy…
            depth += c == '(' ? 1 : c == ')' ? -1 : 0;
            // …znak sumy poza nawiasami (nie po ^, * ani / i nie na początku)…
            if (depth == 0 && c is '+' or '-' && text[from..i].Trim().TrimStart('+', '-').Trim().Length > 0 && !text[..i].TrimEnd().EndsWith('^') && !text[..i].TrimEnd().EndsWith('*') && !text[..i].TrimEnd().EndsWith('/'))
            {
                // …składnik.
                string part = text[from..i].Trim();
                // Znak minus.
                bool negative = part.StartsWith('-');
                // Bez znaku.
                string body = part.TrimStart('+', '-').Trim();
                // Funkcja s…
                if (!TaskSFunctionParser.TryParse("F(s) = " + body, out SFunctionTask? image, out ParseError? problem) || !image.Delay.IsZero)
                {
                    // …nieczytelna.
                    (terms, error) = (null, problem?.Message ?? "w kroku nie ma opóźnienia e^(−τs): wpisz samą funkcję wymierną.");
                    // Porażka.
                    return false;
                }

                // Składnik ze znakiem.
                terms.Add((body, negative ? -image.Function : image.Function));
                // Następny od znaku.
                from = i;
            }
        }

        // Pusta suma…
        if (terms.Count == 0)
        {
            // …błąd.
            (terms, error) = (null, "brakuje wyrażenia.");
            // Porażka.
            return false;
        }

        // Sukces.
        error = null;
        // Wynik.
        return true;
    }

    // Dobrze.
    private static LaplaceStepCheck Correct(string message) => new(LaplaceAnswerVerdict.Correct, message);

    // Źle.
    private static LaplaceStepCheck Wrong(string message) => new(LaplaceAnswerVerdict.Wrong, message);

    // Nieczytelne.
    private static LaplaceStepCheck Unreadable(string message) => new(LaplaceAnswerVerdict.Unreadable, message);

    // (s ± σ)^2 albo s^2 + ω² w zapisie ułamka.
    [GeneratedRegex(@"\(\s*s\s*[+\-]\s*[0-9/]+\s*\)\s*\^\s*2|s\s*\^\s*2\s*\+\s*[0-9/]+\s*\)")]
    private static partial Regex SquareForm();
}
