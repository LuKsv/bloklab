// Biblioteki: błędy zapisu, równania i wyrażenia regularne.
using System.Text.RegularExpressions;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Explains a problem of a typed task (LWE-010): what is wrong, where (a range of characters) and how to correct it. Besides
/// the messages of the parsers it recognizes a missing parenthesis, <c>e-t</c> („czy chodziło o e^(−t)?”), an unknown
/// function, two unknowns in one equation, a nonlinear equation (<c>x·x′</c>, <c>x^2</c>, <c>sin x</c>, <c>1/x</c>) and a
/// coefficient depending on t (<c>t·x′</c>); <see cref="Suspicion"/> warns about <c>x''+4x'+4=0</c> („brakuje x przy 4?”).
/// </summary>
// Wyjaśnienie błędów zapisu zadań; klasa statyczna (generator wyrażeń wymaga partial).
public static partial class TaskDiagnostics
{
    // Wspólny początek komunikatów o równaniach nieliniowych.
    private const string Linear = "Metoda Laplace’a działa dla równań liniowych o stałych współczynnikach";

    // Funkcje, które zna zapis zadań.
    private static readonly string[] KnownFunctions = ["arctan", "sinh", "cosh", "sqrt", "delta", "sin", "cos", "exp", "tan", "cot", "log", "ln", "pi"];

    /// <summary>The problem of <paramref name="text"/>: an error when it is no task, a warning when it is suspicious, otherwise null.</summary>
    // Problem tekstu zadania albo null, gdy wszystko w porządku.
    public static TaskProblem? Check(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Rodzaj zadania.
        TaskClassification classification = TaskClassifier.Classify(text);
        // Rozpoznane: najwyżej ostrzeżenie, inaczej wyjaśniony błąd.
        return classification.IsRecognized ? Suspicion(text) : Explain(text, classification.Error ?? new ParseError(0, "Wpisz zadanie."));
    }

    /// <summary>The <paramref name="error"/> of a parser for <paramref name="text"/>, explained with a range and a suggestion.</summary>
    // Wyjaśnia błąd parsera: miejsce, opis i propozycja.
    public static TaskProblem Explain(string text, ParseError error)
    {
        // Argumenty nie mogą być null.
        ArgumentNullException.ThrowIfNull(text);
        // Błąd też.
        ArgumentNullException.ThrowIfNull(error);
        // Pusty tekst…
        if (text.Trim().Length == 0)
        {
            // …prośba o zadanie.
            return new TaskProblem(0, 0, "Pole zadania jest puste.", "Wpisz np. F(s) = 2/(s^2(3s+1)) albo v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4.");
        }

        // Znaki spoza zapisu…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out ParseError? tokenError))
        {
            // …usuń znak.
            return new TaskProblem(tokenError.Position, Math.Min(1, text.Length - tokenError.Position), tokenError.Message, "Usuń ten znak albo wpisz go tak, jak w tabeli zapisu (np. * zamiast ·, ^ dla potęgi).");
        }

        // Kolejne sprawdzenia, pierwsze trafienie wygrywa.
        return Parentheses(text, tokens)
            ?? ExponentWithoutCaret(text, tokens)
            ?? UnknownFunction(text)
            ?? Nonlinear(tokens)
            ?? TwoUnknowns(tokens)
            ?? Fallback(text, tokens, error);
    }

    /// <summary>A warning for a task that parses but probably not as meant, e.g. <c>x''+4x'+4=0</c> („brakuje x przy 4?”); otherwise null.</summary>
    // Ostrzeżenie dla zapisu poprawnego, ale podejrzanego.
    public static TaskProblem? Suspicion(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Nieznana funkcja przeczytana jako iloczyn liter („ctg(t)” → c·t·g·t)…
        if (UnknownFunction(text) is { } function)
        {
            // …ostrzeżenie.
            return function with { Message = function.Message + " Program przeczytał te litery jako iloczyn stałych.", IsWarning = true };
        }

        // Tylko równanie z jedną niewiadomą…
        if (!OdeParser.TryParse(text, out OdeTask? task, out _) || !TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out _))
        {
            // …inaczej nic.
            return null;
        }

        // Niewiadoma.
        string unknown = task.Equation.Unknown;
        // Samo równanie (bez warunków po przecinku).
        List<TaskToken> equation = [.. tokens.TakeWhile(token => token.Kind is not (TaskTokenKind.Comma or TaskTokenKind.Semicolon or TaskTokenKind.NewLine))];
        // Czy jest sama niewiadoma (bez pochodnej).
        bool plain = equation.Select((token, i) => (token, i)).Any(pair => pair.token.Kind == TaskTokenKind.Name && pair.token.Name == unknown && (pair.i + 1 >= equation.Count || equation[pair.i + 1].Kind != TaskTokenKind.Prime));
        // Jest — wszystko w porządku.
        if (plain)
        {
            // …nic.
            return null;
        }

        // Samotna liczba po lewej stronie (wyraz bez niewiadomej)…
        for (int i = 0; i < equation.Count && equation[i].Kind != TaskTokenKind.Equals; i++)
        {
            // …liczba między znakami sumy…
            bool alone = equation[i].Kind == TaskTokenKind.Number
                && (i == 0 || equation[i - 1].Kind is TaskTokenKind.Plus or TaskTokenKind.Minus)
                && i + 1 < equation.Count && equation[i + 1].Kind is TaskTokenKind.Plus or TaskTokenKind.Minus or TaskTokenKind.Equals;
            // …znaleziona.
            if (alone)
            {
                // Liczba.
                string number = equation[i].Text;
                // Ostrzeżenie z propozycją.
                return new TaskProblem(
                    equation[i].Position,
                    number.Length,
                    $"W równaniu nie ma samego {unknown}, a przy liczbie {number} nie ma niewiadomej.",
                    $"Czy chodziło o {number}{unknown}? Jeśli {number} to wymuszenie, zapisz je po prawej stronie znaku „=”.",
                    IsWarning: true);
            }
        }

        // Nic podejrzanego.
        return null;
    }

    // Nawias bez pary albo niezamknięty.
    private static TaskProblem? Parentheses(string text, IReadOnlyList<TaskToken> tokens)
    {
        // Otwarte nawiasy.
        var open = new Stack<TaskToken>();
        // Po kolei…
        foreach (TaskToken token in tokens)
        {
            // …otwierający…
            if (token.Kind == TaskTokenKind.LeftParenthesis)
            {
                // …na stos.
                open.Push(token);
            }
            // …zamykający bez pary…
            else if (token.Kind == TaskTokenKind.RightParenthesis && !open.TryPop(out _))
            {
                // …błąd w tym miejscu.
                return new TaskProblem(token.Position, 1, "Nawias zamykający „)” nie ma pary.", "Dopisz „(” tam, gdzie zaczyna się wyrażenie w nawiasie, albo usuń ten „)”.");
            }
        }

        // Wszystkie zamknięte…
        if (open.Count == 0)
        {
            // …w porządku.
            return null;
        }

        // Najwcześniejszy niezamknięty nawias.
        TaskToken first = open.Last();
        // Tekst z dopisanymi nawiasami.
        string closed = text.TrimEnd() + new string(')', open.Count);
        // Od nawiasu do końca.
        return new TaskProblem(first.Position, text.TrimEnd().Length - first.Position, "Nawias otwarty tutaj nie jest zamknięty.", $"Dopisz „)” na końcu wyrażenia. Czy chodziło o {closed}?");
    }

    // „e-t” zamiast „e^(-t)”.
    private static TaskProblem? ExponentWithoutCaret(string text, IReadOnlyList<TaskToken> tokens)
    {
        // Po kolei…
        for (int i = 0; i + 1 < tokens.Count; i++)
        {
            // …„e” i od razu minus…
            if (tokens[i].Kind == TaskTokenKind.Function && tokens[i].Name == "e" && tokens[i + 1].Kind == TaskTokenKind.Minus)
            {
                // …koniec wykładnika: liczba i zmienna t za minusem…
                int end = i + 2;
                // …liczby i t…
                while (end < tokens.Count && tokens[end].Kind is TaskTokenKind.Number or TaskTokenKind.Variable)
                {
                    // …dalej.
                    end++;
                }

                // Zakres od „e” do końca wykładnika.
                int start = tokens[i].Position;
                // Koniec w tekście.
                int stop = end > i + 2 ? tokens[end - 1].Position + tokens[end - 1].Text.Length : tokens[i + 1].Position + 1;
                // Wykładnik bez minusa.
                string exponent = text[(tokens[i + 1].Position + 1)..stop].Trim();
                // Propozycja.
                return new TaskProblem(start, stop - start, "Po „e” brakuje znaku potęgi „^”.", $"Czy chodziło o e^(−{(exponent.Length > 0 ? exponent : "t")})? Wykładnik wpisz po ^ w nawiasie.");
            }
        }

        // Brak.
        return null;
    }

    // Nieznana funkcja, np. „tg(t)”.
    private static TaskProblem? UnknownFunction(string text)
    {
        // Każde słowo przed nawiasem…
        foreach (Match match in WordBeforeParenthesis().Matches(text))
        {
            // …słowo…
            string word = match.Groups[1].Value;
            // …znane albo pochodna (dx, dt)…
            if (KnownFunctions.Contains(word) || Derivative().IsMatch(word))
            {
                // …dalej.
                continue;
            }

            // Nieznana funkcja.
            return new TaskProblem(match.Groups[1].Index, word.Length, $"Nie znam funkcji „{word}”.", "Można użyć: e^(at), sin, cos, sinh, cosh, sqrt, tⁿ, 1(t) i δ(t); tangens zapisz jako sin(t)/cos(t).");
        }

        // Brak.
        return null;
    }

    // Niewiadome: litery z pochodną albo zapisane jako x(t).
    private static HashSet<string> Unknowns(IReadOnlyList<TaskToken> tokens, bool withDerivativeOnly)
    {
        // Wynik.
        var unknowns = new HashSet<string>(StringComparer.Ordinal);
        // Po kolei…
        for (int i = 0; i < tokens.Count; i++)
        {
            // …pochodna Leibniza…
            if (tokens[i].Kind == TaskTokenKind.Derivative)
            {
                // …niewiadoma.
                unknowns.Add(tokens[i].Name);
            }
            // …litera z primem…
            else if (tokens[i].Kind == TaskTokenKind.Name && i + 1 < tokens.Count && tokens[i + 1].Kind == TaskTokenKind.Prime)
            {
                // …niewiadoma.
                unknowns.Add(tokens[i].Name);
            }
            // …albo x(t)…
            else if (!withDerivativeOnly && tokens[i].Kind == TaskTokenKind.Name && IsTimeArgument(tokens, i + 1))
            {
                // …niewiadoma.
                unknowns.Add(tokens[i].Name);
            }
        }

        // Wynik.
        return unknowns;
    }

    // Czy od indeksu stoi „(t)”.
    private static bool IsTimeArgument(IReadOnlyList<TaskToken> tokens, int i) =>
        i + 2 < tokens.Count && tokens[i].Kind == TaskTokenKind.LeftParenthesis && tokens[i + 1].Kind == TaskTokenKind.Variable && tokens[i + 1].Text == "t" && tokens[i + 2].Kind == TaskTokenKind.RightParenthesis;

    // Równanie nieliniowe albo o współczynniku zależnym od t.
    private static TaskProblem? Nonlinear(IReadOnlyList<TaskToken> tokens)
    {
        // Niewiadome.
        HashSet<string> unknowns = Unknowns(tokens, withDerivativeOnly: false);
        // Brak niewiadomych…
        if (unknowns.Count == 0)
        {
            // …nic do sprawdzenia.
            return null;
        }

        // Ramki nawiasów; na dnie całe wyrażenie.
        var frames = new Stack<Frame>();
        // Wyrażenie.
        frames.Push(new Frame(0, 0, argument: null, divisor: false));
        // Następny nawias to argument funkcji (nazwa i początek).
        (string Name, int Start)? argument = null;
        // Następny czynnik jest dzielnikiem.
        bool divisor = false;
        // Po kolei…
        for (int i = 0; i < tokens.Count; i++)
        {
            // …token…
            TaskToken token = tokens[i];
            // …bieżąca ramka…
            Frame frame = frames.Peek();
            // …rodzaj…
            switch (token.Kind)
            {
                // Niewiadoma (litera albo pochodna Leibniza).
                case TaskTokenKind.Name when unknowns.Contains(token.Name):
                // Pochodna Leibniza niewiadomej.
                case TaskTokenKind.Derivative when unknowns.Contains(token.Name):
                    {
                        // Koniec wystąpienia: primy, (t), znów primy.
                        int last = i;
                        // Primy…
                        last += last + 1 < tokens.Count && tokens[last + 1].Kind == TaskTokenKind.Prime ? 1 : 0;
                        // …(t)…
                        last += IsTimeArgument(tokens, last + 1) ? 3 : 0;
                        // …primy po (t).
                        last += last + 1 < tokens.Count && tokens[last + 1].Kind == TaskTokenKind.Prime ? 1 : 0;
                        // Koniec w tekście.
                        int end = tokens[last].Position + tokens[last].Text.Length;
                        // Potęga niewiadomej…
                        if (last + 1 < tokens.Count && tokens[last + 1].Kind == TaskTokenKind.Caret)
                        {
                            // …błąd.
                            return Problem(token.Position, last + 2 < tokens.Count ? tokens[last + 2].Position + tokens[last + 2].Text.Length : end, "tu niewiadoma jest w potędze.", $"Niewiadoma i jej pochodne mogą być tylko w pierwszej potędze, np. {token.Name}'' + {token.Name} = 0.");
                        }

                        // Dzielenie przez niewiadomą…
                        if (divisor)
                        {
                            // …błąd.
                            return Problem(token.Position, end, "tu jest dzielenie przez niewiadomą.", $"Dzielić można tylko przez liczby i stałe parametry, np. {token.Name}/2.");
                        }

                        // Funkcja bez nawiasu („sin x”)…
                        if (i > 0 && tokens[i - 1].Kind == TaskTokenKind.Function)
                        {
                            // …błąd.
                            return Problem(tokens[i - 1].Position, end, $"tu niewiadoma jest argumentem funkcji {tokens[i - 1].Name}.", "Pod funkcją może być tylko czas, np. sin(3t) jako wymuszenie.");
                        }

                        // Wykładnik „e^x”…
                        if (i > 1 && tokens[i - 1].Kind == TaskTokenKind.Caret && tokens[i - 2].Kind == TaskTokenKind.Function)
                        {
                            // …błąd.
                            return Problem(tokens[i - 2].Position, end, "tu niewiadoma jest w wykładniku.", "W wykładniku może być tylko czas, np. e^(−2t).");
                        }

                        // Jeszcze jeden czynnik z niewiadomą w iloczynie…
                        if (frame.Term.Add(unknown: true, timeAt: -1) is { } clash)
                        {
                            // …błąd iloczynu.
                            return ProductProblem(frame.Term.Start, end, clash);
                        }

                        // Ramka wie, że ma niewiadomą.
                        frame.HasUnknown = true;
                        // Dalej za wystąpieniem.
                        i = last;
                        // Koniec dzielnika.
                        divisor = false;
                        // Dalej.
                        break;
                    }

                // Czas t.
                case TaskTokenKind.Variable when token.Text == "t":
                    {
                        // Ramka ma czas.
                        frame.HasTime = true;
                        // Czas w iloczynie z niewiadomą…
                        if (frame.Term.Add(unknown: false, timeAt: token.Position) is { } clash)
                        {
                            // …błąd współczynnika.
                            return ProductProblem(frame.Term.Start, token.Position + 1, clash);
                        }

                        // Koniec dzielnika.
                        divisor = false;
                        // Dalej.
                        break;
                    }

                // Funkcja: następny nawias to jej argument.
                case TaskTokenKind.Function:
                    {
                        // Nazwa i początek.
                        argument = (token.Name, token.Position);
                        // Koniec dzielnika.
                        divisor = false;
                        // Dalej.
                        break;
                    }

                // Dzielenie: następny czynnik to dzielnik.
                case TaskTokenKind.Divide:
                    {
                        // Dzielnik.
                        divisor = true;
                        // Dalej.
                        break;
                    }

                // Nawias otwierający.
                case TaskTokenKind.LeftParenthesis:
                    {
                        // Nowa ramka (argument funkcji, gdy była funkcja albo jej wykładnik).
                        frames.Push(new Frame(token.Position, token.Position + 1, argument, divisor));
                        // Zużyte.
                        argument = null;
                        // Zużyte.
                        divisor = false;
                        // Dalej.
                        break;
                    }

                // Nawias zamykający.
                case TaskTokenKind.RightParenthesis when frames.Count > 1:
                    {
                        // Ramka nawiasu.
                        Frame closed = frames.Pop();
                        // Rodzic.
                        Frame parent = frames.Peek();
                        // Koniec w tekście.
                        int end = token.Position + 1;
                        // Niewiadoma pod funkcją albo w wykładniku…
                        if (closed.HasUnknown && closed.Argument is { } function)
                        {
                            // …błąd.
                            return Problem(function.Start, end, $"tu niewiadoma jest argumentem funkcji {function.Name}.", "Pod funkcją może być tylko czas, np. sin(3t) jako wymuszenie.");
                        }

                        // Dzielenie przez nawias z niewiadomą…
                        if (closed.HasUnknown && closed.Divisor)
                        {
                            // …błąd.
                            return Problem(closed.Start, end, "tu jest dzielenie przez niewiadomą.", "Dzielić można tylko przez liczby i stałe parametry, np. x/2.");
                        }

                        // Nawias jako jeden czynnik rodzica…
                        if ((closed.HasUnknown || closed.HasTime) && parent.Term.Add(closed.HasUnknown, closed.HasUnknown ? -1 : closed.Start) is { } clash)
                        {
                            // …błąd iloczynu.
                            return ProductProblem(parent.Term.Start, end, clash);
                        }

                        // Rodzic dziedziczy.
                        parent.HasUnknown |= closed.HasUnknown;
                        // Rodzic dziedziczy.
                        parent.HasTime |= closed.HasTime;
                        // Dalej.
                        break;
                    }

                // Koniec wyrazu sumy.
                case TaskTokenKind.Plus or TaskTokenKind.Minus or TaskTokenKind.Equals or TaskTokenKind.Comma or TaskTokenKind.Semicolon or TaskTokenKind.NewLine:
                    {
                        // Nowy wyraz od następnego tokenu.
                        frame.Term = new Term(i + 1 < tokens.Count ? tokens[i + 1].Position : token.Position + 1);
                        // Koniec dzielnika.
                        divisor = false;
                        // Dalej.
                        break;
                    }

                // Potęga i mnożenie: dzielnik i argument zostają.
                case TaskTokenKind.Caret or TaskTokenKind.Times:
                    {
                        // Dalej.
                        break;
                    }

                // Inne tokeny (liczby, parametry, skok…).
                default:
                    {
                        // Koniec dzielnika.
                        divisor = false;
                        // Koniec argumentu.
                        argument = null;
                        // Dalej.
                        break;
                    }
            }
        }

        // Liniowe.
        return null;
    }

    // Błąd iloczynu: dwie niewiadome albo czas przy niewiadomej.
    private static TaskProblem ProductProblem(int start, int end, Clash clash) => clash == Clash.TwoUnknowns
        ? Problem(start, end, "tu niewiadoma jest mnożona przez niewiadomą.", "Niewiadomą i jej pochodne można mnożyć tylko przez liczby i stałe parametry, np. 3x' + 2x = 0.")
        : Problem(start, end, "tu współczynnik przy niewiadomej zależy od czasu t.", "Współczynniki muszą być stałe, np. 2x' zamiast t·x'.");

    // Problem równania nieliniowego.
    private static TaskProblem Problem(int start, int end, string what, string suggestion) =>
        new(start, Math.Max(1, end - start), Linear + ": " + what, suggestion);

    // Dwie niewiadome w jednym równaniu.
    private static TaskProblem? TwoUnknowns(IReadOnlyList<TaskToken> tokens)
    {
        // Kilka linii albo średnik: to układ, komunikat parsera wystarczy…
        if (tokens.Any(token => token.Kind is TaskTokenKind.NewLine or TaskTokenKind.Semicolon))
        {
            // …nic.
            return null;
        }

        // Niewiadome z pochodną w kolejności zapisu.
        List<string> unknowns = [.. Unknowns(tokens, withDerivativeOnly: true).Order(StringComparer.Ordinal)];
        // Jedna albo żadna…
        if (unknowns.Count < 2)
        {
            // …nic.
            return null;
        }

        // Pierwsze wystąpienie każdej niewiadomej.
        List<TaskToken> first = [.. unknowns.Select(name => tokens.First(token => token.Kind is TaskTokenKind.Name or TaskTokenKind.Derivative && token.Name == name)).OrderBy(token => token.Position)];
        // Druga niewiadoma.
        TaskToken second = first[1];
        // Komunikat.
        return new TaskProblem(
            second.Position,
            second.Text.Length,
            $"W jednym równaniu może być jedna niewiadoma, a są dwie: {first[0].Name} i {second.Name}.",
            $"Jeśli to układ, wpisz każde równanie w osobnej linii albo po średniku; jeśli {second.Name} to stała, usuń znak pochodnej przy {second.Name}.");
    }

    // Błąd parsera z zakresem tokenu i ogólną propozycją.
    private static TaskProblem Fallback(string text, IReadOnlyList<TaskToken> tokens, ParseError error)
    {
        // Pozycja w granicach tekstu.
        int start = Math.Clamp(error.Position, 0, Math.Max(0, text.Length - 1));
        // Token w tym miejscu.
        TaskToken? token = tokens.FirstOrDefault(candidate => candidate.Position == start);
        // Długość: token albo jeden znak.
        int length = Math.Min(token?.Text.Length ?? 1, text.Length - start);
        // Wzór poprawnego zapisu: równanie, funkcja s albo funkcja czasu.
        string example = tokens.Any(candidate => candidate.Kind is TaskTokenKind.Prime or TaskTokenKind.Derivative)
            ? "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4"
            : tokens.Any(candidate => candidate.Kind == TaskTokenKind.Variable && candidate.Text == "s") ? "F(s) = 2/(s^2(3s+1))" : "f(t) = 3te^(-2t)";
        // Problem.
        return new TaskProblem(start, length, error.Message, $"Popraw zaznaczone miejsce; tak wygląda poprawny zapis: {example}.");
    }

    // Słowo z małych liter przed nawiasem.
    [GeneratedRegex(@"(?<![A-Za-z_])([a-z]{2,})\s*\(")]
    private static partial Regex WordBeforeParenthesis();

    // Litery pochodnej Leibniza: dx, dt, d2x.
    [GeneratedRegex(@"^d[a-z]?t?$")]
    private static partial Regex Derivative();

    // Co się zderzyło w iloczynie.
    private enum Clash
    {
        // Dwie niewiadome.
        TwoUnknowns,

        // Czas przy niewiadomej.
        TimeCoefficient,
    }

    // Jeden wyraz sumy: czy ma niewiadomą i czas.
    private sealed class Term(int start)
    {
        // Początek wyrazu w tekście.
        public int Start { get; } = start;

        // Czy jest czynnik z niewiadomą.
        private bool _unknown;

        // Czy jest czynnik z czasem.
        private bool _time;

        // Dodaje czynnik; zwraca zderzenie albo null.
        public Clash? Add(bool unknown, int timeAt)
        {
            // Druga niewiadoma…
            if (unknown && _unknown)
            {
                // …zderzenie.
                return Clash.TwoUnknowns;
            }

            // Niewiadoma przy czasie albo czas przy niewiadomej…
            if ((unknown && _time) || (timeAt >= 0 && _unknown))
            {
                // …zderzenie.
                return Clash.TimeCoefficient;
            }

            // Zapamiętujemy niewiadomą.
            _unknown |= unknown;
            // Zapamiętujemy czas.
            _time |= timeAt >= 0;
            // Bez zderzenia.
            return null;
        }
    }

    // Ramka nawiasu: początek, wyraz bieżący, czy argument funkcji, czy dzielnik.
    private sealed class Frame(int start, int termStart, (string Name, int Start)? argument, bool divisor)
    {
        // Początek nawiasu.
        public int Start { get; } = start;

        // Funkcja, której to argument (albo null).
        public (string Name, int Start)? Argument { get; } = argument;

        // Czy nawias jest dzielnikiem.
        public bool Divisor { get; } = divisor;

        // Bieżący wyraz sumy.
        public Term Term { get; set; } = new(termStart);

        // Czy w środku jest niewiadoma.
        public bool HasUnknown { get; set; }

        // Czy w środku jest czas.
        public bool HasTime { get; set; }
    }
}
