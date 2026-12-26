// Biblioteki: budowanie tekstu, algebra i równania różniczkowe.
using System.Text;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Recognizes the kind of a typed task (LWE-008): <c>F(s) = …</c> is „znajdź oryginał”, <c>f(t) = …</c> or an expression in t
/// is „znajdź transformatę”, an equation with a derivative is a differential equation, several equations are a system, and
/// <c>f∗g</c> or the word „splot” is a convolution. The heading of the set („Znaleźć oryginał”, „Rozwiązać równania”) picks
/// among the kinds the text allows; what stays ambiguous comes back as a list of candidates for the window to ask about.
/// </summary>
// Rozpoznanie rodzaju zadania; klasa statyczna.
public static class TaskClassifier
{
    /// <summary>The kinds <paramref name="text"/> can be, narrowed by the words of <paramref name="heading"/> when given.</summary>
    // Rozpoznaje rodzaj zadania z tekstu i nagłówka.
    public static TaskClassification Classify(string text, string? heading = null)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Rodzaje z samego tekstu.
        (LaplaceTaskKind[] candidates, LaplaceTaskKind[] alternatives, string? message) = FromText(text);
        // Nic nie pasuje…
        if (candidates.Length == 0)
        {
            // …komunikat.
            return new TaskClassification([], message);
        }

        // Rodzaje z nagłówka.
        IReadOnlySet<LaplaceTaskKind> wanted = FromHeading(heading ?? "");
        // Te, na które pozwala tekst i które wskazuje nagłówek (kolejność tekstu).
        LaplaceTaskKind[] chosen = [.. candidates.Concat(alternatives).Where(wanted.Contains)];
        // Nagłówek coś wybrał, inaczej decyduje tekst.
        return new TaskClassification(chosen.Length > 0 ? chosen : candidates);
    }

    /// <summary>The kinds the words of a heading point at („Znaleźć oryginał” → <see cref="LaplaceTaskKind.Inverse"/>); empty when none.</summary>
    // Rodzaje wskazane słowami nagłówka.
    public static IReadOnlySet<LaplaceTaskKind> FromHeading(string heading)
    {
        // Nagłówek nie może być null.
        ArgumentNullException.ThrowIfNull(heading);
        // Małe litery bez polskich znaków.
        string words = Plain(heading);
        // Wynik.
        var kinds = new HashSet<LaplaceTaskKind>();
        // Splot.
        if (words.Contains("splot", StringComparison.Ordinal))
        {
            // …dodajemy.
            kinds.Add(LaplaceTaskKind.Convolution);
        }

        // Układ równań.
        if (words.Contains("uklad", StringComparison.Ordinal))
        {
            // …dodajemy.
            kinds.Add(LaplaceTaskKind.EquationSystem);
        }
        // Równania (jedno albo kilka — rozstrzyga tekst).
        else if (words.Contains("rownan", StringComparison.Ordinal) || words.Contains("rozniczk", StringComparison.Ordinal))
        {
            // …równanie…
            kinds.Add(LaplaceTaskKind.DifferentialEquation);
            // …albo układ.
            kinds.Add(LaplaceTaskKind.EquationSystem);
        }

        // Wartości graniczne.
        if (words.Contains("granicz", StringComparison.Ordinal) || (words.Contains("wartos", StringComparison.Ordinal) && (words.Contains("poczatk", StringComparison.Ordinal) || words.Contains("koncow", StringComparison.Ordinal))))
        {
            // …dodajemy.
            kinds.Add(LaplaceTaskKind.LimitValues);
        }

        // Oryginał (transformata odwrotna)…
        if (words.Contains("oryginal", StringComparison.Ordinal) || words.Contains("odwrotn", StringComparison.Ordinal))
        {
            // …dodajemy.
            kinds.Add(LaplaceTaskKind.Inverse);
        }
        // …albo sama transformata.
        else if (words.Contains("transformat", StringComparison.Ordinal))
        {
            // …dodajemy.
            kinds.Add(LaplaceTaskKind.Forward);
        }

        // Wynik.
        return kinds;
    }

    // Rodzaje z tekstu: pewne, dopuszczalne po nagłówku, komunikat.
    private static (LaplaceTaskKind[] Candidates, LaplaceTaskKind[] Alternatives, string? Message) FromText(string text)
    {
        // Słowo „splot” albo znak ∗…
        if (Plain(text).Contains("splot", StringComparison.Ordinal) || text.Contains('∗', StringComparison.Ordinal))
        {
            // …splot.
            return ([LaplaceTaskKind.Convolution], [], null);
        }

        // Kilka równań…
        if (OdeParser.TryParseSystem(text, out OdeSystem? system, out _) && system.Equations.Length > 1)
        {
            // …układ.
            return ([LaplaceTaskKind.EquationSystem], [], null);
        }

        // Jedno równanie różniczkowe…
        if (OdeParser.TryParse(text, out _, out ParseError? odeError))
        {
            // …równanie.
            return ([LaplaceTaskKind.DifferentialEquation], [], null);
        }

        // Funkcja s.
        bool inS = TaskSFunctionParser.TryParse(text, out _, out ParseError? sError);
        // Funkcja t.
        bool inT = TimeExprParser.TryParse(text, out _, out ParseError? tError);
        // Sama stała pasuje do obu…
        if (inS && inT)
        {
            // …trzeba zapytać.
            return ([LaplaceTaskKind.Inverse, LaplaceTaskKind.Forward], [], null);
        }

        // Funkcja s…
        if (inS)
        {
            // …oryginał albo wartości graniczne.
            return ([LaplaceTaskKind.Inverse], [LaplaceTaskKind.LimitValues], null);
        }

        // Funkcja t…
        if (inT)
        {
            // …iloczyn dwóch funkcji czasu może być splotem.
            return ProductOfTimeFunctions(text) ? ([LaplaceTaskKind.Forward, LaplaceTaskKind.Convolution], [], null) : ([LaplaceTaskKind.Forward], [], null);
        }

        // Nic: komunikat parsera, który najpewniej pasuje.
        return ([], [], LikelyError(text, odeError, sError, tError));
    }

    // Czy tekst to iloczyn z jawnym „*” dwóch czynników zależnych od t (f*g może znaczyć splot).
    private static bool ProductOfTimeFunctions(string text)
    {
        // Tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out _))
        {
            // …nie.
            return false;
        }

        // Liczba czynników z t.
        int timeFactors = 0;
        // Czy bieżący czynnik ma t.
        bool hasTime = false;
        // Głębokość nawiasów.
        int depth = 0;
        // Czy był „*” na zewnątrz nawiasów.
        bool star = false;
        // Po kolei…
        foreach (TaskToken token in tokens)
        {
            // …nawias otwierający…
            if (token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.LeftBracket)
            {
                // …głębiej…
                depth++;
            }
            // …zamykający…
            else if (token.Kind is TaskTokenKind.RightParenthesis or TaskTokenKind.RightBracket)
            {
                // …płycej…
                depth--;
            }
            // …„+”, „−” albo „=” na zewnątrz kończą iloczyn…
            else if (depth == 0 && token.Kind is TaskTokenKind.Plus or TaskTokenKind.Minus or TaskTokenKind.Equals)
            {
                // …nazwa „f(t) =” albo suma: liczymy od nowa…
                (timeFactors, hasTime, star) = (0, false, false);
                // …dalej.
                continue;
            }
            // …„*” na zewnątrz…
            else if (depth == 0 && token.Kind == TaskTokenKind.Times)
            {
                // …koniec czynnika…
                timeFactors += hasTime ? 1 : 0;
                // …nowy czynnik…
                hasTime = false;
                // …był „*”…
                star = true;
                // …dalej.
                continue;
            }

            // …t, skok albo impuls w czynniku.
            hasTime |= token.Kind is TaskTokenKind.UnitStep or TaskTokenKind.Delta || (token.Kind == TaskTokenKind.Variable && token.Text == "t");
        }

        // Dwa czynniki z t połączone „*”.
        return star && timeFactors + (hasTime ? 1 : 0) >= 2;
    }

    // Komunikat parsera, który najpewniej pasuje do tekstu.
    private static string LikelyError(string text, ParseError? odeError, ParseError? sError, ParseError? tError)
    {
        // Błąd znaków…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out ParseError? tokenError))
        {
            // …ten komunikat.
            return tokenError.Message;
        }

        // Pochodna: równanie…
        if (odeError is not null && tokens.Any(token => token.Kind is TaskTokenKind.Prime or TaskTokenKind.Derivative))
        {
            // …komunikat równania.
            return odeError.Message;
        }

        // Zmienna s: funkcja F(s)…
        if (sError is not null && tokens.Any(token => token.Kind == TaskTokenKind.Variable && token.Text == "s"))
        {
            // …komunikat F(s).
            return sError.Message;
        }

        // Inaczej funkcja czasu.
        return tError?.Message ?? "Wpisz funkcję F(s), funkcję czasu f(t) albo równanie różniczkowe.";
    }

    // Małe litery bez polskich znaków (jawna tabela: działa też bez danych globalizacji).
    private static string Plain(string text)
    {
        // Małe litery.
        string lower = text.ToLowerInvariant();
        // Wynik.
        var plain = new StringBuilder(lower.Length);
        // Po kolei…
        foreach (char c in lower)
        {
            // …polska litera na łacińską.
            plain.Append(c switch
            {
                // Ogonki i kreski.
                'ą' => 'a',
                'ć' => 'c',
                'ę' => 'e',
                'ł' => 'l',
                'ń' => 'n',
                'ó' => 'o',
                'ś' => 's',
                'ź' or 'ż' => 'z',
                // Reszta bez zmian.
                _ => c,
            });
        }

        // Wynik.
        return plain.ToString();
    }
}
