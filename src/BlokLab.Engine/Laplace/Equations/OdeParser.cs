// Kolekcje niezmienne, atrybuty null, BigInteger, wyrażenia regularne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Reads a linear differential equation with constant coefficients typed like on paper (D24, docs/DSL.md §10):
/// <c>x'' + 4x' + 13x = 0, x(0) = 1, x'(0) = 0</c>, <c>3x' + e^(-t) + x = 4</c>, <c>½(z' + z) = e^(-t)</c>,
/// <c>d2y/dt2 + 2dy/dt + y = sin 2t</c>. The order is at most <see cref="MaxOrder"/>; the right side may hold constants, tⁿ, e^(at), sin ωt, cos ωt,
/// sinh, cosh, 1(t) and their products that are in the table. Initial conditions may follow after a comma, a semicolon or a new line.
/// The unknown function is the letter marked as a function: with primes (<c>x'</c>), with <c>(t)</c> or in <c>dx/dt</c>;
/// every other letter is a constant parameter (<c>L i' + R i = E</c>, <c>x'' + ω²x = 0, x(0) = A</c>).
/// </summary>
/// <remarks>
/// Multiplication without a sign has the same precedence as <c>*</c> and <c>/</c> and goes from the left, so
/// <c>1/2(z' + z)</c> is <c>½(z′ + z)</c>, as on paper.
/// </remarks>
// Odczyt zadania z równaniem różniczkowym i warunkami początkowymi; klasa statyczna.
public static partial class OdeParser
{
    // Największy wykładnik potęgi.
    private const int MaxExponent = 20;

    /// <summary>The highest order of an equation the program solves (docs/DSL.md §10).</summary>
    // Największy rząd równania.
    public const int MaxOrder = 8;

    // Stała −1.
    private static readonly RationalFunction MinusOne = ParamValue.Of(new BigRational(-1));

    /// <summary>
    /// Parses a system of differential equations (LWE-007): equations in separate lines or after a semicolon, the unknowns found in
    /// all of them, the initial conditions shared; as many equations as unknowns, otherwise a Polish error.
    /// </summary>
    // Czyta układ równań; przy błędzie zwraca opis z pozycją.
    public static bool TryParseSystem(string text, [NotNullWhen(true)] out OdeSystem? system, [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Na razie brak.
        system = null;
        // Warunek „dv(0+)/dt” jak „dv/dt(0+)”.
        text = PointInsideLeibniz().Replace(text, "d$1$2/dt$4($3)");
        // Tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            // …porażka.
            return false;
        }

        // Części.
        List<List<TaskToken>> segments = Split(tokens);
        // Próbujemy…
        try
        {
            // …równania to części, które nie są warunkami…
            List<List<TaskToken>> equations = [.. segments.Where(segment => !LooksLikeCondition(segment))];
            // …brak…
            if (equations.Count == 0)
            {
                // …błąd.
                throw new SyntaxException(0, "Wpisz równania układu w osobnych liniach, np. x' = -x + y i y' = x - y.");
            }

            // …niewiadome ze wszystkich równań, w kolejności tekstu…
            List<string> names = [];
            // …każde równanie…
            foreach (string name in equations.SelectMany(equation => FindUnknowns(equation, single: false)))
            {
                // …nowa nazwa…
                if (!names.Contains(name))
                {
                    // …dodajemy.
                    names.Add(name);
                }
            }

            // …liczba równań różna od liczby niewiadomych…
            if (names.Count != equations.Count)
            {
                // …błąd.
                throw new SyntaxException(0, $"Układ ma {equations.Count} {Plural(equations.Count, "równanie", "równania", "równań")} i {names.Count} {Plural(names.Count, "niewiadomą", "niewiadome", "niewiadomych")} ({string.Join(", ", names)}); liczba równań musi być równa liczbie niewiadomych.");
            }

            // …stan wspólny…
            var state = new State { Unknowns = [.. names] };
            // …równania…
            ImmutableArray<OdeSystemEquation> read = [.. equations.Select(equation => new Parser(equation, state, text.Length).ParseSystemEquation())];
            // …rząd każdej niewiadomej…
            var orders = names.ToDictionary(name => name, name => read.Max(equation => equation.OrderOf(name)), StringComparer.Ordinal);
            // …warunki…
            var conditions = names.ToDictionary(name => name, _ => ImmutableSortedDictionary.CreateBuilder<int, RationalFunction>(), StringComparer.Ordinal);
            // …każda część-warunek…
            foreach (List<TaskToken> segment in segments.Where(LooksLikeCondition))
            {
                // …czytamy…
                (string name, int order, RationalFunction value, int position) = new Parser(segment, state, text.Length).ParseNamedCondition();
                // …rząd za wysoki…
                if (order >= orders[name])
                {
                    // …błąd…
                    throw new SyntaxException(position, $"Najwyższa pochodna {name} w układzie ma rząd {orders[name]}, więc warunki są potrzebne do rzędu {orders[name] - 1}. Usuń ten warunek.");
                }

                // …powtórzony…
                if (!conditions[name].TryAdd(order, value))
                {
                    // …błąd.
                    throw new SyntaxException(position, "Ten warunek początkowy jest wpisany dwa razy. Zostaw jeden.");
                }
            }

            // …układ.
            system = new OdeSystem([.. names], read, conditions.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value.ToImmutable(), StringComparer.Ordinal))
            {
                // Chwila warunków.
                Instant = state.BeforeStart ? ConditionInstant.BeforeStart : ConditionInstant.AfterStart,
            };
            // Bez błędu.
            error = null;
            // Sukces.
            return true;
        }
        // Błąd zapisu…
        catch (SyntaxException exception)
        {
            // …opis…
            error = exception.Error;
            // …porażka.
            return false;
        }
    }

    // Polska forma liczebnika: 1 równanie, 2 równania, 5 równań.
    private static string Plural(int count, string one, string few, string many) =>
        count == 1 ? one : count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? few : many;

    /// <summary>Parses an equation with optional conditions; on failure returns the first error (Polish message with a hint).</summary>
    // Czyta tekst zadania; przy błędzie zwraca opis z pozycją.
    public static bool TryParse(string text, [NotNullWhen(true)] out OdeTask? task, [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Na razie brak zadania.
        task = null;
        // Warunek „dv(0+)/dt” jak „dv/dt(0+)” (ta sama długość, więc pozycje błędów się nie zmieniają).
        text = PointInsideLeibniz().Replace(text, "d$1$2/dt$4($3)");
        // Dzielimy tekst na tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            // …porażka.
            return false;
        }

        // Części rozdzielone przecinkami.
        List<List<TaskToken>> segments = Split(tokens);
        // Pusto…
        if (segments.Count == 0)
        {
            // …podpowiedź…
            error = new ParseError(0, "Wpisz równanie, np. x'' + 4x' + 13x = 0.");
            // …porażka.
            return false;
        }

        // Próbujemy czytać…
        try
        {
            // …części, które nie są warunkami…
            List<int> candidates = [.. Enumerable.Range(0, segments.Count).Where(i => !LooksLikeCondition(segments[i]))];
            // …definicje sygnałów wejściowych (u = 1(t), LRR-014)…
            SortedDictionary<int, string> definitions = InputDefinitions(segments, candidates);
            // …u(t) jako sygnał, a nie skok jednostkowy, gdy u jest określone…
            if (definitions.ContainsValue("u"))
            {
                // …zamieniamy tokeny skoku „u” na nazwę.
                segments = [.. segments.Select(s => s.Select(t => t is { Kind: TaskTokenKind.UnitStep, Text: "u" } ? t with { Kind = TaskTokenKind.Name, Name = "u" } : t).ToList())];
            }
            // …pierwsza pozostała część to równanie…
            int equationIndex = candidates.FirstOrDefault(i => !definitions.ContainsKey(i), -1);
            // …brak…
            if (equationIndex < 0)
            {
                // …błąd.
                throw new SyntaxException(segments[0][0].Position, "Brakuje równania: wpisane są same warunki początkowe. Wpisz np. x' + 2x = 0.");
            }

            // Stan z niewiadomą.
            var state = new State { Unknown = FindUnknown(segments[equationIndex], definitions.Values) };
            // Każda definicja sygnału…
            foreach ((int index, string name) in definitions)
            {
                // …nazwa powtórzona…
                if (state.Inputs.ContainsKey(name))
                {
                    // …błąd.
                    throw new SyntaxException(segments[index][0].Position, $"Sygnał {name} jest określony dwa razy. Zostaw jedną definicję.");
                }

                // …czytamy sygnał.
                state.Inputs[name] = new Parser(segments[index], state, text.Length).ParseSignal();
            }

            // Czytamy równanie.
            LinearOde equation = new Parser(segments[equationIndex], state, text.Length).ParseEquation();
            // Warunki.
            var conditions = ImmutableSortedDictionary.CreateBuilder<int, RationalFunction>();
            // Dla każdej części…
            for (int i = 0; i < segments.Count; i++)
            {
                // …poza równaniem i definicjami sygnałów…
                if (i != equationIndex && !definitions.ContainsKey(i))
                {
                    // …czytamy warunek…
                    (int order, RationalFunction value, int position) = new Parser(segments[i], state, text.Length).ParseCondition();
                    // …rząd za wysoki…
                    if (order >= equation.Order)
                    {
                        // …błąd…
                        throw new SyntaxException(position, $"Równanie jest rzędu {equation.Order}, więc potrzebne są warunki do pochodnej rzędu {equation.Order - 1}. Usuń ten warunek.");
                    }

                    // …powtórzony…
                    if (!conditions.TryAdd(order, value))
                    {
                        // …błąd.
                        throw new SyntaxException(position, "Ten warunek początkowy jest wpisany dwa razy. Zostaw jeden.");
                    }
                }
            }

            // Warunki w 0⁻, a pochodna sygnału ze skokiem w 0 (impuls)…
            if (state.BeforeStart && equation.Inputs.FirstOrDefault(JumpsAtZero) is { } jumping)
            {
                // …błąd: warunki w 0⁺.
                throw new SyntaxException(0, $"Sygnał {jumping.Name} ma skok w chwili 0, więc jego pochodna zawiera impuls δ(t). Podaj warunki w 0⁺ (np. {equation.Unknown}(0+) = 0) albo wpisz impuls wprost w równanie.");
            }

            // Zadanie.
            task = new OdeTask(equation, conditions.ToImmutable())
            {
                // Równanie tak, jak je wpisano.
                Typed = TypedEquation.Show(segments[equationIndex]),
                // Chwila warunków: 0⁻, gdy tak je zapisano.
                Instant = state.BeforeStart ? ConditionInstant.BeforeStart : ConditionInstant.AfterStart,
            };
            // Bez błędu.
            error = null;
            // Sukces.
            return true;
        }
        // Błąd składni…
        catch (SyntaxException e)
        {
            // …opis…
            error = e.Error;
            // …porażka.
            return false;
        }
    }

    /// <summary>Parses a value typed into a field of an initial condition: <c>2</c>, <c>-1/2</c>, <c>0,5</c>, <c>⅔</c>, <c>A</c>, <c>U/R</c>; empty means 0.</summary>
    // Czyta samą wartość (stałą).
    public static bool TryParseValue(string text, out RationalFunction value, [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Domyślnie 0.
        value = RationalFunction.Zero;
        // Tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            // …porażka.
            return false;
        }

        // Pusto…
        if (tokens.Count == 0)
        {
            // …zero.
            return true;
        }

        // Próbujemy…
        try
        {
            // …parser…
            var parser = new Parser([.. tokens], new State(), text.Length);
            // …wartość…
            value = parser.ParseConstantToEnd();
            // …sukces.
            return true;
        }
        // Błąd składni…
        catch (SyntaxException e)
        {
            // …opis…
            error = e.Error;
            // …porażka.
            return false;
        }
    }

    // Splits at commas, semicolons and line breaks outside parentheses.
    private static List<List<TaskToken>> Split(IReadOnlyList<TaskToken> tokens)
    {
        // Części.
        var segments = new List<List<TaskToken>>();
        // Bieżąca część.
        var current = new List<TaskToken>();
        // Głębokość nawiasów.
        int depth = 0;
        // Dla każdego tokenu…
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
                // …płycej.
                depth = Math.Max(0, depth - 1);
            }

            // …separator poza nawiasem…
            if (depth == 0 && token.Kind is TaskTokenKind.Comma or TaskTokenKind.Semicolon or TaskTokenKind.NewLine)
            {
                // …część niepusta…
                if (current.Count > 0)
                {
                    // …zapisujemy…
                    segments.Add(current);
                }

                // …nowa część.
                current = [];
            }
            // …inny token…
            else
            {
                // …do części.
                current.Add(token);
            }
        }

        // Ostatnia część…
        if (current.Count > 0)
        {
            // …zapisujemy.
            segments.Add(current);
        }

        // Wynik.
        return segments;
    }

    // The unknown: the one name written as a function (x', x(t), dx/dt); null when there is none.
    private static string? FindUnknown(List<TaskToken> tokens, IEnumerable<string>? inputs = null) => FindUnknowns(tokens, single: true, inputs).FirstOrDefault();

    // The parts u = … (or u(t) = …) that define a signal used in another part: index → name (LRR-014).
    private static SortedDictionary<int, string> InputDefinitions(List<List<TaskToken>> segments, List<int> candidates)
    {
        // Wynik.
        var found = new SortedDictionary<int, string>();
        // Dla każdej części…
        foreach (int i in candidates)
        {
            // …tokeny…
            List<TaskToken> segment = segments[i];
            // …nie zaczyna się nazwą (u(t) czytane jako skok też)…
            if (segment is not [{ Kind: TaskTokenKind.Name or TaskTokenKind.UnitStep } first, ..] || InputName(first) is not { } name)
            {
                // …pomijamy.
                continue;
            }

            // …pozycja „=” (po u albo po u(t))…
            int equals = segment.Count > 4 && segment[1].Kind == TaskTokenKind.LeftParenthesis && segment[2] is { Kind: TaskTokenKind.Variable, Name: "t" } && segment[3].Kind == TaskTokenKind.RightParenthesis ? 4 : 1;
            // …to nie „u = …” albo nazwa jest też po prawej…
            if (equals >= segment.Count || segment[equals].Kind != TaskTokenKind.Equals || segment.Skip(equals + 1).Any(t => t.Kind is TaskTokenKind.Name or TaskTokenKind.Derivative && t.Name == name || InputName(t) == name))
            {
                // …pomijamy.
                continue;
            }

            // …nazwa użyta w innej części…
            // (a w tej części zostaje inna niewiadoma: „x(t) = 2” przy x′ + x = 0 to zły warunek, nie sygnał)…
            if (candidates.Any(j => j != i && segments[j].Any(t => t.Kind is TaskTokenKind.Derivative && t.Name == name || InputName(t) == name)
                && FindUnknowns(segments[j], single: false, [name]).Count > 0))
            {
                // …definicja.
                found[i] = name;
            }
        }

        // Wynik.
        return found;
    }

    // Nazwa tokenu jako sygnału: nazwa albo „u” czytane jako skok; inaczej null.
    private static string? InputName(TaskToken token) => token switch
    {
        // Nazwa.
        { Kind: TaskTokenKind.Name } => token.Name,
        // u(t) czytane jako skok.
        { Kind: TaskTokenKind.UnitStep, Text: "u" } => "u",
        // Inne.
        _ => null,
    };

    // Czy pochodna sygnału użyta w równaniu ma w 0 impuls (sygnał albo niższa pochodna ma skok).
    private static bool JumpsAtZero(OdeInput input) =>
        Enumerable.Range(0, input.Order).Any(j => !TimeCalculus.ValueAtZero(TimeCalculus.Derivative(input.Signal, j)).IsZero);

    // The names written as functions, in the order of the text; with single, a second name is an error.
    private static List<string> FindUnknowns(List<TaskToken> tokens, bool single, IEnumerable<string>? inputs = null)
    {
        // Nazwy sygnałów wejściowych (nie są niewiadomymi).
        HashSet<string> skipped = [.. inputs ?? []];
        // Znalezione nazwy.
        List<string> found = [];
        // Dla każdego tokenu…
        for (int i = 0; i < tokens.Count; i++)
        {
            // …token…
            TaskToken token = tokens[i];
            // …czy oznaczony jako funkcja…
            bool marked = token switch
            {
                // …dx/dt…
                { Kind: TaskTokenKind.Derivative, Name.Length: > 0 } => true,
                // …∫x dt…
                { Kind: TaskTokenKind.Integral } => true,
                // …nazwa po d/dt…
                { Kind: TaskTokenKind.Name } when i > 0 && (tokens[i - 1] is { Kind: TaskTokenKind.Derivative, Name.Length: 0 }
                    || (i > 1 && tokens[i - 1].Kind == TaskTokenKind.LeftParenthesis && tokens[i - 2] is { Kind: TaskTokenKind.Derivative, Name.Length: 0 })) => true,
                // …nazwa z primem albo (t)…
                { Kind: TaskTokenKind.Name } => (i + 1 < tokens.Count && tokens[i + 1].Kind == TaskTokenKind.Prime)
                    || (i + 3 < tokens.Count && tokens[i + 1].Kind == TaskTokenKind.LeftParenthesis && tokens[i + 2] is { Kind: TaskTokenKind.Variable, Name: "t" } && tokens[i + 3].Kind == TaskTokenKind.RightParenthesis),
                // …inne nie.
                _ => false,
            };
            // …nieoznaczony albo sygnał wejściowy…
            if (!marked || skipped.Contains(token.Name))
            {
                // …pomijamy.
                continue;
            }

            // …już jest…
            if (found.Contains(token.Name))
            {
                // …dalej.
                continue;
            }

            // …druga nazwa w jednym równaniu…
            if (single && found.Count > 0)
            {
                // …błąd: jedna niewiadoma.
                throw new SyntaxException(token.Position, $"W równaniu może być jedna niewiadoma funkcja: jest „{found[0]}”, a tu „{token.Name}”. Litery bez (t) i bez ′ są stałymi parametrami. Kilka równań z kilkoma niewiadomymi zapisz w osobnych liniach (układ).");
            }

            // …nowa niewiadoma.
            found.Add(token.Name);
        }

        // Wynik.
        return found;
    }

    // x(0) = …, x'(0+) = …, dx/dt(0) = …
    private static bool LooksLikeCondition(List<TaskToken> segment)
    {
        // Pozycja.
        int i = 0;
        // Nazwa…
        if (i < segment.Count && segment[i].Kind == TaskTokenKind.Name)
        {
            // …dalej…
            i++;
            // …prim…
            if (i < segment.Count && segment[i].Kind == TaskTokenKind.Prime)
            {
                // …dalej.
                i++;
            }
        }
        // Pochodna dx/dt…
        else if (i < segment.Count && segment[i] is { Kind: TaskTokenKind.Derivative, Name.Length: > 0 })
        {
            // …dalej.
            i++;
        }
        // Inaczej…
        else
        {
            // …nie warunek.
            return false;
        }

        // Dalej (0), (0+) albo (0−).
        return i + 2 < segment.Count
            && segment[i].Kind == TaskTokenKind.LeftParenthesis
            && (segment[i + 1] is { Kind: TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus } || segment[i + 1] is { Kind: TaskTokenKind.Number } n && n.Number.IsZero)
            && segment[i + 2].Kind == TaskTokenKind.RightParenthesis;
    }

    // Warunek w zapisie Leibniza z punktem w środku: dv(0+)/dt, d2x(0)/dt2.
    [GeneratedRegex(@"\bd(\^?\d+)?([A-Za-z](?:_[A-Za-z0-9]+)?)\((0(?:\+|-|⁺|⁻|−)?)\)/dt(\^?\d+)?")]
    private static partial Regex PointInsideLeibniz();

    // Wspólny stan parsera.
    private sealed class State
    {
        // Niewiadoma.
        public string? Unknown { get; set; }

        // Tożsamości do pokazania.
        public List<MathNode> Identities { get; } = [];

        // Czy zapis Leibniza.
        public bool Leibniz { get; set; }

        // Niewiadome układu (null: jedno równanie z niewiadomą Unknown).
        public ImmutableSortedSet<string>? Unknowns { get; set; }

        // Czy nazwa to niewiadoma.
        public bool IsUnknown(string name) => Unknowns?.Contains(name) ?? name == Unknown;

        // Czy któryś warunek podano jawnie w 0⁺.
        public bool AfterStart { get; set; }

        // Czy któryś warunek podano w 0⁻.
        public bool BeforeStart { get; set; }

        // Sygnały wejściowe: nazwa → sygnał (LRR-014).
        public Dictionary<string, ImmutableArray<ParamTimeTerm>> Inputs { get; } = new(StringComparer.Ordinal);

        // Najwyższa użyta pochodna każdego sygnału (posortowane po nazwie).
        public SortedDictionary<string, int> InputOrders { get; } = new(StringComparer.Ordinal);
    }

    // A linear combination of the derivatives of the unknown and of known functions of time.
    private readonly record struct Form(ImmutableArray<OdeTerm> Terms)
    {
        // Stała jako wyraz.
        public static Form Constant(RationalFunction value) =>
            new(value.IsZero ? [] : [new OdeTerm(value, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero))]);

        // Znany sygnał jako wyraz.
        public static Form Known(ParamTimeTerm term) =>
            new(term.Coefficient.IsZero ? [] : [new OdeTerm(term.Coefficient, 0, term.WithCoefficient(RationalFunction.One))]);

        // Czy stała.
        public bool IsConstant => Terms.All(t => !t.IsShifted && t.Known is { Power: 0, Shape: TimeShape.Plain } k && k.Rate.IsZero);

        // Czy ma sygnał przesunięty.
        public bool HasShifted => Terms.Any(t => t.IsShifted);

        // Skok albo impuls przesunięty.
        public static Form Shifted(BigRational delay, bool impulse) =>
            new([new OdeTerm(RationalFunction.One, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero)) { Delay = delay, Impulse = impulse }]);

        // Czy ma niewiadomą.
        public bool HasUnknown => Terms.Any(t => t.IsUnknown);

        // Wartość stałej.
        public RationalFunction ConstantValue => Terms.Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient);

        // Przemnożenie.
        public Form Scaled(RationalFunction factor) =>
            factor.IsZero ? new Form([]) : new Form([.. Terms.Select(t => t with { Coefficient = t.Coefficient * factor })]);

        // Suma.
        public Form Plus(Form other) => new(Terms.AddRange(other.Terms));
    }

    // Parser zstępujący tokenów.
    private sealed class Parser(List<TaskToken> tokens, State state, int textLength)
    {
        // Pozycja.
        private int _index;

        // Bieżący token.
        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        // Token dalej.
        private TaskToken? Peek(int offset) => _index + offset < tokens.Count ? tokens[_index + offset] : null;

        // Pozycja w tekście.
        private int Position => Current?.Position ?? textLength;

        // Czyta równanie „lewa = prawa”.
        public LinearOde ParseEquation()
        {
            // Obie strony.
            (Form left, Form right, int equalsPosition) = ParseSides();
            // Brak niewiadomej…
            if (state.Unknown is null)
            {
                // …błąd.
                throw new SyntaxException(0, "W równaniu nie ma niewiadomej funkcji. Oznacz ją pochodną albo (t), np. x' + 2x = 1 albo x'(t) + 2x(t) = 1; same litery (A, R, ω) to stałe parametry.");
            }

            // Próbujemy…
            try
            {
                // …zbudować równanie…
                return new LinearOde(state.Unknown, left.Terms, right.Terms, state.Leibniz ? DerivativeNotation.Leibniz : DerivativeNotation.Prime)
                {
                    // …z tożsamościami…
                    Identities = [.. state.Identities.Distinct()],
                    // …i sygnałami wejściowymi.
                    Inputs = [.. state.InputOrders.Select(p => new OdeInput(p.Key, state.Inputs[p.Key], p.Value))],
                };
            }
            // Brak pochodnej…
            catch (ArgumentException)
            {
                // …błąd.
                throw new SyntaxException(equalsPosition, $"W równaniu nie ma pochodnej {state.Unknown}′ (albo pochodne się skracają), więc to nie jest równanie różniczkowe.");
            }
        }

        // Czyta jedno równanie układu: współczynniki przy każdej niewiadomej i wymuszenie.
        public OdeSystemEquation ParseSystemEquation()
        {
            // Obie strony.
            (Form left, Form right, int equalsPosition) = ParseSides();
            // Wyrazy z niewiadomymi: lewa z plusem, prawa z minusem.
            var unknown = left.Terms.Where(t => t.IsUnknown).Concat(right.Terms.Where(t => t.IsUnknown).Select(t => t.Negated())).ToList();
            // Całka w układzie…
            if (left.Terms.Concat(right.Terms).Any(t => t.IsIntegral))
            {
                // …błąd.
                throw new SyntaxException(equalsPosition, "W układzie równań całka ∫ nie jest jeszcze obsługiwana. Zróżniczkuj równanie albo wprowadź nową niewiadomą q = ∫x dt (q′ = x).");
            }

            // Przesunięte wymuszenie…
            if (left.Terms.Concat(right.Terms).Any(t => t.IsShifted))
            {
                // …błąd.
                throw new SyntaxException(equalsPosition, "W układzie równań wymuszenie z opóźnieniem nie jest jeszcze obsługiwane. Wpisz wymuszenie bez przesunięcia w czasie.");
            }

            // Współczynniki według niewiadomej.
            var coefficients = ImmutableSortedDictionary.CreateBuilder<string, ImmutableArray<RationalFunction>>(StringComparer.Ordinal);
            // Każda niewiadoma układu…
            foreach (string name in state.Unknowns!)
            {
                // …jej wyrazy…
                var terms = unknown.Where(t => t.Function == name).ToList();
                // …brak…
                if (terms.Count == 0)
                {
                    // …pomijamy.
                    continue;
                }

                // …współczynniki przy pochodnych…
                var values = new RationalFunction[terms.Max(t => t.Order) + 1];
                // …zera…
                Array.Fill(values, RationalFunction.Zero);
                // …sumujemy…
                foreach (OdeTerm term in terms)
                {
                    // …współczynnik.
                    values[term.Order] += term.Coefficient;
                }

                // …bez zer na końcu…
                int highest = Array.FindLastIndex(values, c => !c.IsZero);
                // …coś zostało…
                if (highest >= 0)
                {
                    // …zapisujemy.
                    coefficients[name] = [.. values.Take(highest + 1)];
                }
            }

            // Bez niewiadomych…
            if (coefficients.Count == 0)
            {
                // …błąd.
                throw new SyntaxException(equalsPosition, "W tym równaniu nie ma żadnej niewiadomej (albo się skracają). Każde równanie układu musi zawierać niewiadome funkcje.");
            }

            // Wymuszenie: prawa minus lewa.
            ImmutableArray<ParamTimeTerm> forcing = TimeCalculus.Combine(
                right.Terms.Where(t => !t.IsUnknown).Select(t => t.KnownWithCoefficient!)
                    .Concat(left.Terms.Where(t => !t.IsUnknown).Select(t => t.KnownWithCoefficient!.WithCoefficient(-t.KnownWithCoefficient!.Coefficient))));
            // Równanie układu.
            return new OdeSystemEquation(coefficients.ToImmutable(), forcing);
        }

        // Czyta obie strony „lewa = prawa” (bez sprawdzania niewiadomej).
        private (Form Left, Form Right, int EqualsPosition) ParseSides()
        {
            // Lewa strona.
            Form left = ParseSum();
            // Brak „=”…
            if (Current is not { Kind: TaskTokenKind.Equals })
            {
                // …błąd.
                throw Current is { } token
                    ? Unexpected(token)
                    : new SyntaxException(textLength, "Brakuje znaku „=” i prawej strony równania. Dopisz np. „= 0”.");
            }

            // Pozycja „=”.
            int equalsPosition = Current.Position;
            // Za „=”.
            _index++;
            // Podwójne „==”…
            if (Current is { Kind: TaskTokenKind.Equals } doubled)
            {
                // …błąd.
                throw new SyntaxException(doubled.Position, "Wpisz jeden znak „=”, a nie „==”.");
            }

            // Koniec tekstu…
            if (Current is null)
            {
                // …błąd.
                throw new SyntaxException(textLength, "Po znaku „=” brakuje prawej strony. Dopisz np. 0.");
            }

            // Prawa strona.
            Form right = ParseSum();
            // Coś zostało…
            if (Current is { } extra)
            {
                // …błąd.
                throw extra.Kind == TaskTokenKind.Equals
                    ? new SyntaxException(extra.Position, "W równaniu może być tylko jeden znak „=”. Warunki początkowe oddziel przecinkiem.")
                    : Unexpected(extra);
            }

            // Obie strony.
            return (left, right, equalsPosition);
        }

        // Czyta warunek x'(0) = wartość.
        public (int Order, RationalFunction Value, int Position) ParseCondition()
        {
            // Warunek bez nazwy (nazwę sprawdza ParseNamedCondition).
            (_, int order, RationalFunction value, int position) = ParseNamedCondition();
            // Rząd, wartość i pozycja.
            return (order, value, position);
        }

        // Czyta warunek z nazwą funkcji.
        public (string Name, int Order, RationalFunction Value, int Position) ParseNamedCondition()
        {
            // Pierwszy token.
            TaskToken first = Current!;
            // Rząd.
            int order = 0;
            // Nazwa.
            string name;
            // dx/dt…
            if (first.Kind == TaskTokenKind.Derivative)
            {
                // …nazwa…
                name = first.Name;
                // …rząd…
                order = first.Order;
                // …dalej.
                _index++;
            }
            // Inaczej…
            else
            {
                // …nazwa…
                name = first.Name;
                // …dalej…
                _index++;
                // …prim…
                if (Current is { Kind: TaskTokenKind.Prime } prime)
                {
                    // …rząd…
                    order = prime.Order;
                    // …dalej.
                    _index++;
                }
            }

            // Inna funkcja niż niewiadoma układu…
            if (state.Unknowns is { } unknowns && !unknowns.Contains(name))
            {
                // …błąd.
                throw new SyntaxException(first.Position, $"Warunek dotyczy „{name}”, a niewiadome układu to {string.Join(", ", unknowns)}.");
            }

            // Inna funkcja niż niewiadoma…
            if (state.Unknowns is null && state.Unknown is not null && name != state.Unknown)
            {
                // …błąd.
                throw new SyntaxException(first.Position, $"Warunek dotyczy „{name}”, a niewiadomą w równaniu jest „{state.Unknown}”.");
            }

            // Punkt (0).
            ExpectInitialPoint();
            // Brak „=”…
            if (Current is not { Kind: TaskTokenKind.Equals })
            {
                // …błąd.
                throw new SyntaxException(Position, "Po warunku x(0) wpisz „=” i wartość, np. x(0) = 1.");
            }

            // Za „=”.
            _index++;
            // Wartość.
            RationalFunction value = ParseConstantToEnd();
            // Wynik.
            return (name, order, value, first.Position);
        }

        // „(0)”, „(0+)”, „(0⁺)”, „(0-)” after the name of a condition; any other point is an error, never silently t = 0.
        private void ExpectInitialPoint()
        {
            // Brak nawiasu…
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis } open)
            {
                // …błąd.
                throw new SyntaxException(Position, "Warunek początkowy zapisz z punktem w nawiasie, np. x(0) = 1.");
            }

            // Punkt.
            TaskToken? point = _index + 1 < tokens.Count ? tokens[_index + 1] : null;
            // Czy zero.
            bool zero = point is { Kind: TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus } || point is { Kind: TaskTokenKind.Number } n && n.Number.IsZero;
            // Nie zero albo brak nawiasu…
            if (!zero || _index + 2 >= tokens.Count || tokens[_index + 2].Kind != TaskTokenKind.RightParenthesis)
            {
                // …błąd.
                throw new SyntaxException(point?.Position ?? open.Position, "Program rozwiązuje zagadnienie początkowe: warunki podaj w t = 0, np. x(0) = 2.");
            }

            // Chwila 0⁻ albo jawne 0⁺.
            if (point!.Kind == TaskTokenKind.ZeroMinus)
            {
                // Warunek przed chwilą 0.
                state.BeforeStart = true;
            }
            // Jawne 0⁺…
            else if (point.Kind == TaskTokenKind.ZeroPlus)
            {
                // …warunek po chwili 0.
                state.AfterStart = true;
            }

            // Obie chwile w jednym zadaniu…
            if (state.AfterStart && state.BeforeStart)
            {
                // …błąd.
                throw new SyntaxException(point.Position, "Podaj wszystkie warunki początkowe w tej samej chwili: wszystkie w 0⁺ albo wszystkie w 0⁻.");
            }

            // Za nawias.
            _index += 3;
        }

        // Czyta stałą do końca.
        public RationalFunction ParseConstantToEnd()
        {
            // Początek.
            int start = Position;
            // Koniec tekstu…
            if (Current is null)
            {
                // …błąd.
                throw new SyntaxException(textLength, "Brakuje wartości. Wpisz liczbę, np. 1 albo -1/2.");
            }

            // Wyrażenie.
            Form value = ParseSum();
            // Coś zostało…
            if (Current is { } extra)
            {
                // …błąd.
                throw Unexpected(extra);
            }

            // Nie stała…
            if (!value.IsConstant)
            {
                // …błąd.
                throw new SyntaxException(start, "Wartość warunku początkowego musi być stałą: liczbą albo parametrem, np. 2, -1/2 albo A.");
            }

            // Wartość.
            return value.ConstantValue;
        }

        // Suma wyrazów.
        private Form ParseSum()
        {
            // Pierwszy.
            Form left = ParseProduct();
            // Dopóki + albo −…
            while (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } op)
            {
                // …dalej…
                _index++;
                // …wyraz…
                Form right = ParseProduct();
                // …dodajemy ze znakiem.
                left = left.Plus(op.Kind == TaskTokenKind.Plus ? right : right.Scaled(MinusOne));
            }

            // Wynik.
            return left;
        }

        // Iloczyn czynników.
        private Form ParseProduct()
        {
            // Pierwszy.
            Form left = ParseUnary();
            // Dopóki są tokeny…
            while (Current is { } next)
            {
                // …razy…
                if (next.Kind == TaskTokenKind.Times)
                {
                    // …dalej…
                    _index++;
                    // …mnożymy.
                    left = Multiply(left, ParseUnary(), next.Position);
                }
                // …dzielenie…
                else if (next.Kind == TaskTokenKind.Divide)
                {
                    // …dalej…
                    _index++;
                    // …dzielnik…
                    Form divisor = ParseUnary();
                    // …nie stały…
                    if (!divisor.IsConstant)
                    {
                        // …błąd…
                        throw new SyntaxException(next.Position, "Dzielić można tylko przez stałą (liczbę albo parametr). Zapisz np. x/2 albo x/R.");
                    }

                    // …zero…
                    if (divisor.ConstantValue.IsZero)
                    {
                        // …błąd…
                        throw new SyntaxException(next.Position, "Dzielenie przez zero. Popraw mianownik.");
                    }

                    // …mnożymy przez odwrotność.
                    left = left.Scaled(divisor.ConstantValue.Inverse());
                }
                // …czynnik bez znaku…
                else if (StartsFactor(next))
                {
                    // …mnożymy.
                    left = Multiply(left, ParsePower(), next.Position);
                }
                // …inne…
                else
                {
                    // …koniec.
                    break;
                }
            }

            // Wynik.
            return left;
        }

        // Czy token zaczyna czynnik.
        private static bool StartsFactor(TaskToken token) => token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.Variable
            or TaskTokenKind.Name or TaskTokenKind.Function or TaskTokenKind.Derivative or TaskTokenKind.UnitStep or TaskTokenKind.Delta or TaskTokenKind.Pi or TaskTokenKind.Integral;

        // Znak przed czynnikiem.
        private Form ParseUnary()
        {
            // + albo −…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                // …dalej…
                _index++;
                // …czynnik…
                Form operand = ParseUnary();
                // …ze znakiem.
                return sign.Kind == TaskTokenKind.Minus ? operand.Scaled(MinusOne) : operand;
            }

            // Inaczej potęga.
            return ParsePower();
        }

        // Potęga.
        private Form ParsePower() => ApplyPower(ParseAtom());

        // value^n (and value^a^b = value^(a^b): a tower of exponents is read from the right, as on paper).
        private Form ApplyPower(Form value)
        {
            // Brak „^”…
            if (Current is not { Kind: TaskTokenKind.Caret } caret)
            {
                // …bez zmian.
                return value;
            }

            // Za „^”.
            _index++;
            // Wykładnik.
            int exponent = ReadInteger(caret.Position);
            // Niewiadoma w potędze…
            if (value.HasUnknown)
            {
                // …błąd (równanie liniowe).
                throw new SyntaxException(caret.Position, "Niewiadoma nie może być w potędze: równanie ma być liniowe.");
            }

            // Stała…
            if (value.IsConstant)
            {
                // …wartość…
                RationalFunction constant = value.ConstantValue;
                // …0 w ujemnej potędze…
                if (exponent < 0 && constant.IsZero)
                {
                    // …błąd…
                    throw new SyntaxException(caret.Position, "Dzielenie przez zero: 0 w ujemnej potędze.");
                }

                // …potęga stałej.
                return Form.Constant(exponent < 0 ? constant.Inverse().Pow(-exponent) : constant.Pow(exponent));
            }

            // Ujemny wykładnik funkcji czasu…
            if (exponent < 0)
            {
                // …błąd.
                throw new SyntaxException(caret.Position, "Funkcji czasu w ujemnej potędze (np. 1/t) nie ma w tablicy transformat.");
            }

            // Wynik.
            Form result = Form.Constant(RationalFunction.One);
            // Mnożymy tyle razy…
            for (int i = 0; i < exponent; i++)
            {
                // …ile wykładnik.
                result = Multiply(result, value, caret.Position);
            }

            // Wynik.
            return result;
        }

        // Czyta wykładnik całkowity (może być w nawiasie).
        private int ReadInteger(int caretPosition)
        {
            // Nawias…
            bool parenthesis = Current is { Kind: TaskTokenKind.LeftParenthesis };
            // …jest…
            if (parenthesis)
            {
                // …pomijamy.
                _index++;
            }

            // Znak.
            int sign = 1;
            // Jest znak…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } signToken)
            {
                // …minus albo plus…
                sign = signToken.Kind == TaskTokenKind.Minus ? -1 : 1;
                // …dalej.
                _index++;
            }

            // Nie liczba całkowita w zakresie…
            if (Current is not { Kind: TaskTokenKind.Number } number || !number.Number.IsInteger || number.Number > MaxExponent)
            {
                // …błąd.
                throw new SyntaxException(Current?.Position ?? caretPosition, $"Wykładnik potęgi musi być liczbą całkowitą do {MaxExponent}, np. t^2.");
            }

            // Za liczbą.
            _index++;
            // Wieża wykładników.
            int value = RaiseByTower((int)number.Number.Numerator);
            // Był nawias…
            if (parenthesis)
            {
                // …coś innego niż „)”…
                if (Current is not null and not { Kind: TaskTokenKind.RightParenthesis })
                {
                    // t^(1/2), t^(2t): more than one integer in the parentheses, so the exponent itself is wrong.
                    throw new SyntaxException(number.Position, $"Wykładnik potęgi musi być liczbą całkowitą do {MaxExponent}, np. t^2.");
                }

                // …zamknięcie…
                ExpectRight();
                // …wieża za nawiasem.
                value = RaiseByTower(value);
            }

            // Wynik ze znakiem.
            return sign * value;
        }

        // 2^3^2 = 2^(3^2): an exponent written over the exponent belongs to it (read from the right).
        private int RaiseByTower(int value)
        {
            // Brak wyższego „^”…
            if (Current is not { Kind: TaskTokenKind.Caret } tower)
            {
                // …bez zmian.
                return value;
            }

            // Za „^”.
            _index++;
            // Wyższy wykładnik.
            int upper = ReadInteger(tower.Position);
            // Potęga.
            BigInteger raised = upper < 0 ? BigInteger.MinusOne : BigInteger.Pow(value, upper);
            // Ujemny albo za duży…
            if (upper < 0 || raised > MaxExponent)
            {
                // …błąd.
                throw new SyntaxException(tower.Position, $"Wykładnik potęgi musi być liczbą całkowitą do {MaxExponent}, np. t^2.");
            }

            // Wynik.
            return (int)raised;
        }

        // Czyta podstawowy element wyrażenia.
        private Form ParseAtom()
        {
            // Koniec tekstu…
            if (Current is not { } token)
            {
                // …błąd.
                throw new SyntaxException(textLength, "Wyrażenie kończy się za wcześnie. Dopisz brakujący składnik.");
            }

            // Według rodzaju tokenu…
            switch (token.Kind)
            {
                // …liczba…
                case TaskTokenKind.Number:
                    // …zapis 1e5…
                    if (ScientificNotation(token) is { } written)
                    {
                        // …błąd z podpowiedzią…
                        throw new SyntaxException(token.Position, $"Zapis {written.Text} nie jest obsługiwany: wpisz {written.Value}.");
                    }

                    // …dalej…
                    _index++;
                    // …stała.
                    return Form.Constant(ParamValue.Of(token.Number));
                // …czas t…
                case TaskTokenKind.Variable when token.Name == "t":
                    // …dalej…
                    _index++;
                    // …t jako funkcja czasu.
                    return Form.Known(new ParamTimeTerm(RationalFunction.One, 1, RationalFunction.Zero));
                // …inna zmienna (s)…
                case TaskTokenKind.Variable:
                    // …błąd.
                    throw new SyntaxException(token.Position, "W równaniu różniczkowym zmienną jest czas t, a nie s. Transformatę program policzy sam.");
                // …sygnał wejściowy (u, u′, u″)…
                case TaskTokenKind.Name when state.Inputs.ContainsKey(token.Name):
                    // …jego pochodna.
                    return Input(token, 0);
                // …niewiadoma…
                case TaskTokenKind.Name when state.IsUnknown(token.Name):
                    // …wyraz z niewiadomą.
                    return Unknown(token, token.Name, 0, primesAllowed: true);
                // …inna nazwa…
                case TaskTokenKind.Name:
                    // …parametr.
                    return Parameter(token);
                // …du/dt sygnału wejściowego…
                case TaskTokenKind.Derivative when state.Inputs.ContainsKey(token.Name):
                    // …jego pochodna.
                    return Input(token, token.Order);
                // …dx/dt…
                case TaskTokenKind.Derivative when token.Name.Length > 0:
                    // …zapis Leibniza…
                    state.Leibniz = true;
                    // …wyraz z niewiadomą.
                    return Unknown(token, token.Name, token.Order, primesAllowed: false);
                // …całka niewiadomej…
                case TaskTokenKind.Integral when state.IsUnknown(token.Name):
                    // …dalej…
                    _index++;
                    // …wyraz rzędu −1 (W6).
                    return new Form([new OdeTerm(RationalFunction.One, -1, null) { Function = token.Name }]);
                // …całka innej funkcji…
                case TaskTokenKind.Integral:
                    // …błąd.
                    throw new SyntaxException(token.Position, $"Całkę ∫ można wziąć tylko z niewiadomej funkcji {state.Unknown}, a tu jest „{token.Name}”.");
                // …samo d/dt…
                case TaskTokenKind.Derivative:
                    // …operator.
                    return Operator(token);
                // …nawias…
                case TaskTokenKind.LeftParenthesis:
                    // …dalej…
                    _index++;
                    // …wnętrze…
                    Form inner = ParseSum();
                    // …zamknięcie…
                    ExpectRight();
                    // …wynik.
                    return inner;
                // …e albo exp…
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    // …wykładnicza.
                    return Exponential(token);
                // …sin, cos, sinh, cosh…
                case TaskTokenKind.Function when token.Name is "sin" or "cos" or "sinh" or "cosh":
                    // …trygonometryczna.
                    return Trigonometric(token);
                // …pierwiastek…
                case TaskTokenKind.Function when token.Name == "sqrt":
                    // …błąd.
                    throw new SyntaxException(token.Position, "Pierwiastek √ zwykle nie jest liczbą wymierną, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną albo oznacz stałą literą (parametrem), np. a.");
                // …inna funkcja…
                case TaskTokenKind.Function:
                    // …błąd.
                    throw new SyntaxException(token.Position, $"Funkcji „{token.Text}” nie ma w tablicy transformat. Można użyć: e^(at), sin, cos, sinh, cosh, tⁿ i stałych.");
                // …skok…
                case TaskTokenKind.UnitStep:
                    // …skok.
                    return UnitStep(token);
                // …impuls…
                case TaskTokenKind.Delta:
                    // …dalej…
                    _index++;
                    // …impuls przesunięty.
                    return Form.Shifted(ShiftArgument(token, "δ"), impulse: true);
                // …π…
                case TaskTokenKind.Pi:
                    // …błąd.
                    throw new SyntaxException(token.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
                // …nawias kwadratowy…
                case TaskTokenKind.LeftBracket or TaskTokenKind.RightBracket:
                    // …błąd.
                    throw new SyntaxException(token.Position, "Użyj zwykłych nawiasów ( ).");
                // …0⁺ poza warunkiem…
                case TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus:
                    // …błąd.
                    throw new SyntaxException(token.Position, "Zapis 0⁺ pasuje tylko do warunku początkowego, np. x(0+) = 1, oddzielonego przecinkiem.");
                // …inne…
                default:
                    // …błąd.
                    throw Unexpected(token);
            }
        }

        // d/dt x, d/dt(x), d^2/dt^2 x: the operator before the unknown, the same as dx/dt.
        private Form Operator(TaskToken token)
        {
            // Podpowiedź.
            const string Hint = "Po d/dt wpisz niewiadomą funkcję, np. d/dt x, albo zapisz pochodną jako dx/dt lub x'.";
            // Czy nawias po d/dt.
            bool parenthesis = Peek(1) is { Kind: TaskTokenKind.LeftParenthesis } && Peek(2) is { Kind: TaskTokenKind.Name };
            // Nazwa po operatorze.
            TaskToken? name = parenthesis ? Peek(2) : Peek(1);
            // Nie niewiadoma…
            if (name is not { Kind: TaskTokenKind.Name } || !state.IsUnknown(name.Name))
            {
                // …błąd.
                throw new SyntaxException(token.Position, Hint);
            }

            // Za operator.
            _index += parenthesis ? 2 : 1;
            // Zapis Leibniza.
            state.Leibniz = true;
            // Wyraz.
            Form form = Unknown(token, name.Name, token.Order, primesAllowed: false);
            // Był nawias…
            if (parenthesis)
            {
                // …zamknięcie.
                ExpectRight();
            }

            // Wynik.
            return form;
        }

        // The k-th derivative of a named input signal (u′ of u = 1 − e^(−t) is e^(−t)), for t > 0.
        private Form Input(TaskToken token, int order)
        {
            // Za nazwę.
            _index++;
            // Prim…
            if (order == 0 && Current is { Kind: TaskTokenKind.Prime } prime)
            {
                // …rząd…
                order = prime.Order;
                // …dalej.
                _index++;
            }

            // (t) po nazwie…
            if (Current is { Kind: TaskTokenKind.LeftParenthesis } && Peek(1) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(2) is { Kind: TaskTokenKind.RightParenthesis })
            {
                // …pomijamy.
                _index += 3;
            }

            // Za wysoki rząd…
            if (order > MaxOrder)
            {
                // …błąd.
                throw new SyntaxException(token.Position, $"Program liczy pochodne do rzędu {MaxOrder}, a tu jest pochodna rzędu {order}. Sprawdź liczbę primów.");
            }

            // Najwyższa użyta pochodna.
            state.InputOrders[token.Name] = Math.Max(order, state.InputOrders.GetValueOrDefault(token.Name));
            // Pochodna jako suma znanych sygnałów.
            return TimeCalculus.Derivative(state.Inputs[token.Name], order).Aggregate(new Form([]), (sum, term) => sum.Plus(Form.Known(term)));
        }

        // Czyta definicję sygnału wejściowego „u = 1(t)”: znana funkcja czasu bez opóźnień.
        public ImmutableArray<ParamTimeTerm> ParseSignal()
        {
            // Nazwa sygnału.
            TaskToken name = tokens[0];
            // Za „=”.
            _index = tokens.FindIndex(t => t.Kind == TaskTokenKind.Equals) + 1;
            // Pusto…
            if (Current is null)
            {
                // …błąd.
                throw new SyntaxException(textLength, $"Po „{name.Name} =” brakuje sygnału, np. {name.Name} = 1(t).");
            }

            // Sygnał.
            Form signal = ParseSum();
            // Coś zostało…
            if (Current is { } extra)
            {
                // …błąd.
                throw Unexpected(extra);
            }

            // Z niewiadomą…
            if (signal.HasUnknown)
            {
                // …błąd.
                throw new SyntaxException(name.Position, $"Sygnał {name.Name} musi być znaną funkcją czasu, bez niewiadomej {state.Unknown}.");
            }

            // Z opóźnieniem albo impulsem…
            if (signal.HasShifted)
            {
                // …błąd.
                throw new SyntaxException(name.Position, $"Sygnał {name.Name} z opóźnieniem 1(t − τ) albo z impulsem δ wpisz wprost w równanie.");
            }

            // Sygnał jako suma wyrazów.
            return TimeCalculus.Combine(signal.Terms.Select(t => t.KnownWithCoefficient!));
        }

        // A constant such as A, R_1, ω.
        private Form Parameter(TaskToken token)
        {
            // Zła nazwa…
            if (!Symbol.TryCreate(token.Name, out Symbol? symbol, out string? message))
            {
                // …błąd.
                throw new SyntaxException(token.Position, message);
            }

            // Dalej.
            _index++;
            // Stała.
            return Form.Constant(RationalFunction.Of(symbol));
        }

        // Wyraz z niewiadomą i jej pochodną.
        private Form Unknown(TaskToken token, string name, int order, bool primesAllowed)
        {
            // Inna nazwa…
            if (!state.IsUnknown(name))
            {
                // …błąd.
                throw new SyntaxException(token.Position, $"W równaniu może być jedna niewiadoma funkcja: jest „{state.Unknown}”, a tu „{name}”. Litery bez (t) i bez ′ są stałymi parametrami.");
            }

            // Dalej.
            _index++;
            // Prim…
            if (primesAllowed && Current is { Kind: TaskTokenKind.Prime } prime)
            {
                // …rząd…
                order = prime.Order;
                // …dalej.
                _index++;
            }

            // Za wysoki rząd…
            if (order > MaxOrder)
            {
                // …błąd.
                throw new SyntaxException(token.Position, $"Program rozwiązuje równania do rzędu {MaxOrder}, a tu jest pochodna rzędu {order}. Sprawdź liczbę primów.");
            }

            // Nawias po nazwie…
            if (Current is { Kind: TaskTokenKind.LeftParenthesis })
            {
                // …(t)…
                if (Peek(1) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(2) is { Kind: TaskTokenKind.RightParenthesis })
                {
                    // …pomijamy…
                    _index += 3;
                    // …prim po (t)…
                    if (Current is { Kind: TaskTokenKind.Prime } late)
                    {
                        // …błąd.
                        throw new SyntaxException(late.Position, $"Zapisz pochodną jako {name}'(t) albo {name}'.");
                    }
                }
                // …liczba w nawiasie…
                else if (Peek(1) is { Kind: TaskTokenKind.Number or TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus })
                {
                    // …błąd: warunek osobno.
                    throw new SyntaxException(Current.Position, "Warunek początkowy oddziel od równania przecinkiem, np. x' + x = 0, x(0) = 1.");
                }
            }

            // Wyraz.
            return new Form([new OdeTerm(RationalFunction.One, order, null) { Function = name }]);
        }

        // 1e5, 2.5e-3 written without spaces: the number, the letter e and an exponent right after it.
        private (string Text, string Value)? ScientificNotation(TaskToken number)
        {
            // Koniec liczby.
            int end = number.Position + number.Text.Length;
            // Brak e tuż za nią…
            if (Peek(1) is not { Kind: TaskTokenKind.Function, Name: "e" } letter || letter.Position != end)
            {
                // …nie.
                return null;
            }

            // Następny token.
            int next = 2;
            // Ujemny wykładnik.
            bool negative = false;
            // Minus tuż za e…
            if (Peek(next) is { Kind: TaskTokenKind.Minus } minus && minus.Position == letter.Position + 1)
            {
                // …ujemny…
                negative = true;
                // …dalej.
                next++;
            }

            // Brak liczby tuż za…
            if (Peek(next) is not { Kind: TaskTokenKind.Number } power || power.Position != Peek(next - 1)!.Position + Peek(next - 1)!.Text.Length || !power.Number.IsInteger || power.Number > 30)
            {
                // …nie.
                return null;
            }

            // Zapis.
            string text = number.Text + "e" + (negative ? "-" : "") + power.Text;
            // Zapis i wartość.
            return (text, ShiftPoint(number.Text, negative ? -(int)power.Number.Numerator : (int)power.Number.Numerator));
        }

        // The decimal point of a number moved by k places (k < 0: to the left), written plainly: 2.5, −3 → 0.0025.
        private static string ShiftPoint(string number, int k)
        {
            // Separator.
            char separator = number.Contains(',', StringComparison.Ordinal) ? ',' : '.';
            // Pozycja przecinka.
            int point = number.IndexOfAny(['.', ',']);
            // Same cyfry.
            string digits = point < 0 ? number : number.Remove(point, 1);
            // Nowa pozycja.
            int position = (point < 0 ? number.Length : point) + k;
            // Wynik z przecinkiem.
            string result = position <= 0
                ? "0" + separator + new string('0', -position) + digits
                : position >= digits.Length
                    ? digits + new string('0', position - digits.Length)
                    : digits[..position] + separator + digits[position..];
            // Część całkowita.
            string whole = result.Split(separator)[0].TrimStart('0');
            // Część ułamkowa.
            string fraction = result.Contains(separator, StringComparison.Ordinal) ? result.Split(separator)[1].TrimEnd('0') : "";
            // Wynik.
            return (whole.Length == 0 ? "0" : whole) + (fraction.Length == 0 ? "" : separator + fraction);
        }

        // e^(at), e^-at, exp(at).
        private Form Exponential(TaskToken token)
        {
            // Dalej.
            _index++;
            // Wykładnik.
            Form exponent;
            // exp…
            if (token.Name == "exp")
            {
                // …brak nawiasu…
                if (Current is not { Kind: TaskTokenKind.LeftParenthesis })
                {
                    // …błąd…
                    throw new SyntaxException(Position, "Po „exp” wpisz wykładnik w nawiasie, np. exp(-2t).");
                }

                // …dalej…
                _index++;
                // …wnętrze…
                exponent = ParseSum();
                // …zamknięcie.
                ExpectRight();
            }
            // e…
            else
            {
                // …brak „^”…
                if (Current is not { Kind: TaskTokenKind.Caret })
                {
                    // …błąd…
                    throw new SyntaxException(token.Position, "„e” to liczba niewymierna, jak π, a program liczy dokładnie na ułamkach. Funkcję wykładniczą wpisz z wykładnikiem, np. e^(-2t).");
                }

                // …dalej…
                _index++;
                // …nawias…
                if (Current is { Kind: TaskTokenKind.LeftParenthesis })
                {
                    // …dalej…
                    _index++;
                    // …wnętrze…
                    exponent = ParseSum();
                    // …zamknięcie…
                    ExpectRight();
                    // …potęga.
                    exponent = ApplyPower(exponent);
                }
                // …bez nawiasu…
                else
                {
                    // …krótki argument.
                    exponent = ShortArgument();
                }
            }

            // Współczynnik przy t.
            RationalFunction rate = MultipleOfTime(exponent, token.Position, "Wykładnik e musi mieć postać a·t, np. e^(-2t), e^(-t/3) albo e^(-at).");
            // Funkcja wykładnicza.
            return Form.Known(new ParamTimeTerm(RationalFunction.One, 0, rate));
        }

        // sin 3t, sin(3t), cos t; sinh and cosh as sums of exponentials.
        private Form Trigonometric(TaskToken token)
        {
            // Dalej.
            _index++;
            // Argument.
            Form argument;
            // Nawias…
            if (Current is { Kind: TaskTokenKind.LeftParenthesis })
            {
                // …dalej…
                _index++;
                // …wnętrze…
                argument = ParseSum();
                // …zamknięcie.
                ExpectRight();
            }
            // Bez nawiasu…
            else
            {
                // …krótki argument.
                argument = ShortArgument();
            }

            // ω.
            RationalFunction omega = MultipleOfTime(argument, token.Position, $"Argument {token.Name} musi mieć postać ω·t, np. {token.Name}(3t) albo {token.Name}(ωt).");
            // Zero…
            if (omega.IsZero)
            {
                // …stała 1 albo 0.
                return Form.Constant(token.Name is "cos" or "cosh" ? RationalFunction.One : RationalFunction.Zero);
            }

            // 1/2.
            RationalFunction half = ParamValue.Of(new BigRational(1, 2));
            // Znak ω.
            RationalFunction sign = ParamValue.IsNegative(omega) ? MinusOne : RationalFunction.One;
            // Zero.
            RationalFunction zero = RationalFunction.Zero;
            // Według funkcji…
            return token.Name switch
            {
                // …sinus…
                "sin" => Form.Known(new ParamTimeTerm(sign, 0, zero, TimeShape.Sine, ParamValue.Abs(omega))),
                // …cosinus…
                "cos" => Form.Known(new ParamTimeTerm(RationalFunction.One, 0, zero, TimeShape.Cosine, ParamValue.Abs(omega))),
                // …sinh jako wykładnicze…
                "sinh" => Form.Known(new ParamTimeTerm(half, 0, omega)).Plus(Form.Known(new ParamTimeTerm(-half, 0, -omega))),
                // …cosh jako wykładnicze.
                _ => Form.Known(new ParamTimeTerm(half, 0, omega)).Plus(Form.Known(new ParamTimeTerm(half, 0, -omega))),
            };
        }

        // Without parentheses: [sign] [number] t, e.g. e^-2t, sin 3t.
        private Form ShortArgument()
        {
            // Współczynnik.
            RationalFunction factor = RationalFunction.One;
            // Znak…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                // …minus…
                factor = sign.Kind == TaskTokenKind.Minus ? MinusOne : RationalFunction.One;
                // …dalej.
                _index++;
            }

            // Liczba…
            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                // …mnożymy…
                factor *= ParamValue.Of(number.Number);
                // …dalej.
                _index++;
            }

            // Brak t…
            if (Current is not { Kind: TaskTokenKind.Variable, Name: "t" })
            {
                // …błąd.
                throw new SyntaxException(Position, "Argument funkcji wpisz w nawiasie, np. e^(-2t) albo sin(3t).");
            }

            // Token t.
            TaskToken time = Current;
            // Dalej.
            _index++;
            // t z ewentualną potęgą.
            Form raised = ApplyPower(Form.Known(new ParamTimeTerm(RationalFunction.One, 1, RationalFunction.Zero)));
            // Współczynnik razy t.
            return Multiply(Form.Constant(factor), raised, time.Position);
        }

        // Współczynnik a z wyrażenia a·t.
        private static RationalFunction MultipleOfTime(Form form, int position, string message)
        {
            // Puste…
            if (form.Terms.IsEmpty)
            {
                // …zero.
                return RationalFunction.Zero;
            }

            // Nie postać a·t…
            if (form.HasUnknown || form.Terms.Any(t => t.Known is not { Power: 1, Shape: TimeShape.Plain } k || !k.Rate.IsZero))
            {
                // …błąd.
                throw new SyntaxException(position, message);
            }

            // a.
            return form.ConstantValue;
        }

        // Skok jednostkowy 1(t − τ).
        private Form UnitStep(TaskToken token)
        {
            // Dalej.
            _index++;
            // Opóźnienie.
            BigRational delay = ShiftArgument(token, "1");
            // Bez opóźnienia to stała 1.
            return delay.IsZero ? Form.Constant(RationalFunction.One) : Form.Shifted(delay, impulse: false);
        }

        // (t) or (t − τ) with a number τ ≥ 0, after 1 or δ.
        private BigRational ShiftArgument(TaskToken token, string name)
        {
            // Komunikat.
            string message = $"Po {name} wpisz argument (t) albo (t − τ) z liczbą τ ≥ 0, np. {name}(t-2).";
            // Brak „(t”…
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis } || Peek(1) is not { Kind: TaskTokenKind.Variable, Name: "t" })
            {
                // …błąd.
                throw new SyntaxException(token.Position, message);
            }

            // Za „(t”.
            _index += 2;
            // Opóźnienie.
            BigRational delay = BigRational.Zero;
            // „− π”…
            if (Current is { Kind: TaskTokenKind.Minus } && Peek(1) is { Kind: TaskTokenKind.Pi } pi)
            {
                // …błąd.
                throw new SyntaxException(pi.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
            }

            // „− liczba”…
            if (Current is { Kind: TaskTokenKind.Minus } && Peek(1) is { Kind: TaskTokenKind.Number } number)
            {
                // …opóźnienie…
                delay = number.Number;
                // …dalej…
                _index += 2;
                // …ułamek…
                if (Current is { Kind: TaskTokenKind.Divide } && Peek(1) is { Kind: TaskTokenKind.Number } below && !below.Number.IsZero)
                {
                    // …dzielimy…
                    delay /= below.Number;
                    // …dalej.
                    _index += 2;
                }
            }

            // Brak „)”…
            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                // …błąd.
                throw new SyntaxException(Current?.Position ?? token.Position, message);
            }

            // Za „)”.
            _index++;
            // Wynik.
            return delay;
        }

        // Iloczyn dwóch wyrażeń.
        private Form Multiply(Form left, Form right, int position)
        {
            // Lewe stałe…
            if (left.IsConstant)
            {
                // …skalujemy prawe.
                return right.Scaled(left.ConstantValue);
            }

            // Prawe stałe…
            if (right.IsConstant)
            {
                // …skalujemy lewe.
                return left.Scaled(right.ConstantValue);
            }

            // Niewiadoma razy nie-stała…
            if (left.HasUnknown || right.HasUnknown)
            {
                // …błąd.
                throw new SyntaxException(position, "Niewiadomą można mnożyć tylko przez stałą: liczbę albo parametr (równanie liniowe o stałych współczynnikach).");
            }

            // Przesunięty razy nie-stała…
            if (left.HasShifted || right.HasShifted)
            {
                // …błąd.
                throw new SyntaxException(position, "Skok 1(t − τ) i impuls δ(t − τ) można mnożyć tylko przez stałą. Iloczyn z inną funkcją rozpisz osobno.");
            }

            // Wyrazy wyniku.
            var terms = new List<ParamTimeTerm>();
            // Każdy z każdym…
            foreach (OdeTerm a in left.Terms)
            {
                // …wyrazem…
                foreach (OdeTerm b in right.Terms)
                {
                    // …iloczyn funkcji czasu…
                    terms.AddRange(TimeCalculus.Product(a.KnownWithCoefficient!, b.KnownWithCoefficient!));
                    // …dwie trygonometryczne…
                    if (a.Known!.Shape != TimeShape.Plain && b.Known!.Shape != TimeShape.Plain)
                    {
                        // sin·cos, sin²: the product-to-sum formula is shown in the solution.
                        MathNode first = TimeDisplay.Magnitude(a.Known!);
                        // …iloczyn albo kwadrat…
                        MathNode product = a.Known == b.Known
                            ? new MathNode.Power(first, new MathNode.Number(2))
                            : MathNode.ProductOf(first, TimeDisplay.Magnitude(b.Known!));
                        // …zapamiętujemy tożsamość.
                        state.Identities.Add(MathNode.EquationOf(product, TimeDisplay.Sum(TimeCalculus.Product(a.Known!, b.Known!))));
                    }
                }
            }

            // Wynik uproszczony.
            return new Form([.. TimeCalculus.Combine(terms).SelectMany(t => Form.Known(t).Terms)]);
        }

        // Wymaga „)”.
        private void ExpectRight()
        {
            // Brak…
            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                // …błąd.
                throw new SyntaxException(Position, "Brakuje nawiasu zamykającego „)”.");
            }

            // Dalej.
            _index++;
        }

        // Błąd dla niespodziewanego tokenu…
        private static SyntaxException Unexpected(TaskToken token) => token.Kind switch
        {
            // …„)” bez pary…
            TaskTokenKind.RightParenthesis => new SyntaxException(token.Position, "Nawias zamykający „)” nie ma pary. Dopisz „(” albo usuń „)”."),
            // …„=” bez lewej strony…
            TaskTokenKind.Equals => new SyntaxException(token.Position, "Po lewej stronie „=” czegoś brakuje. Wpisz np. x' + x = 1."),
            // …liczba bez działania…
            TaskTokenKind.Number => new SyntaxException(token.Position, $"Brakuje działania przed „{token.Text}”. Wpisz +, −, * albo /."),
            // …inne.
            _ => new SyntaxException(token.Position, $"Nie rozumiem „{token.Text}” w tym miejscu."),
        };
    }

    // Wewnętrzny wyjątek z pozycją błędu.
    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        // Opis błędu.
        public ParseError Error { get; } = new(position, message);
    }
}
