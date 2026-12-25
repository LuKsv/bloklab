// Biblioteki: kolekcje niezmienne, wyrażenia regularne, tekst, algebra, schemat, parser funkcji czasu.
using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The text of a circuit task (ELE-003), one statement per line (<c>#</c> starts a comment):
/// <list type="bullet">
/// <item>a part: <c>R1 1 2</c> (name, plus node, minus node, optional value: <c>R1 1 2 10</c>); the first letter gives the kind:
/// R resistor, L inductor, C capacitor, e or E voltage source, j or J current source; node 0 is the ground;</item>
/// <item>a value: <c>R1 = 10</c>, <c>C = 1/2</c> (a part without a value stays the symbol of its name);</item>
/// <item>the input: <c>e(t) = u0*(1 - e^(-t/(R*C)))</c> (also chooses the input source), or <c>wejście: e</c>;</item>
/// <item>the output: <c>wyjście: uC</c>, <c>u(C)</c>, <c>u_C</c>, <c>i(L)</c>, <c>iL</c>, <c>u(2,0)</c>;</item>
/// <item>an initial value: <c>uC(0) = 1</c>, <c>iL(0+) = 0</c> (missing ones are zero);</item>
/// <item>what to compute: <c>policz: równanie, transmitancja, odpowiedź, stan</c>.</item>
/// </list>
/// </summary>
// Zapis tekstowy zadania z obwodem: parser i drukarka.
public static partial class CircuitScript
{
    /// <summary>Reads a task; on mistakes returns null and the mistakes with their lines (the circuit is also validated).</summary>
    // Odczyt zadania z tekstu.
    public static CircuitTask? Parse(string text, out ImmutableArray<CircuitScriptError> errors)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Błędy.
        List<CircuitScriptError> found = [];
        // Elementy w kolejności zapisu, z linią.
        List<(CircuitPart Part, int Line)> parts = [];
        // Wartości z osobnych linii.
        List<(string Name, RationalFunction Value, int Line)> values = [];
        // Warunki początkowe.
        List<(char Kind, string Name, RationalFunction Value, int Line)> initials = [];
        // Wymuszenie: nazwa źródła, funkcja i linia.
        (string Name, TimeExpr Function, int Line)? forcing = null;
        // Wybrane wejście.
        string? input = null;
        // Wyjście.
        CircuitOutput? output = null;
        // Pytania (null: domyślne).
        CircuitQuestion? questions = null;
        // Linie tekstu.
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        // Każda linia.
        for (int index = 0; index < lines.Length; index++)
        {
            // Numer linii od 1.
            int number = index + 1;
            // Linia bez komentarza i spacji na końcach.
            string line = StripComment(lines[index]).Trim();
            // Pusta.
            if (line.Length == 0)
            {
                // Dalej.
                continue;
            }

            // Słowo kluczowe z dwukropkiem.
            Match keyword = KeywordPattern().Match(line);
            // Wyjście, wejście albo pytania.
            if (keyword.Success)
            {
                // Słowo bez polskich znaków, małymi literami.
                string key = Plain(keyword.Groups[1].Value);
                // Treść po dwukropku.
                string rest = keyword.Groups[2].Value.Trim();
                // Wybór słowa.
                switch (key)
                {
                    // Wyjście.
                    case "wyjscie":
                        // Odczyt wyjścia.
                        output = ParseOutput(rest);
                        // Niezrozumiałe.
                        if (output is null)
                        {
                            // Błąd.
                            found.Add(new(number, $"Nie rozumiem wyjścia „{rest}”. Wpisz napięcie elementu (uC, u(C)), prąd elementu (iL, i(L)) albo napięcie między węzłami (u(2,0))."));
                        }

                        // Koniec przypadku.
                        break;
                    // Wejście.
                    case "wejscie":
                        // Nazwa źródła.
                        input = rest;
                        // Koniec przypadku.
                        break;
                    // Pytania.
                    case "policz":
                        // Odczyt listy.
                        questions = ParseQuestions(rest, number, found);
                        // Koniec przypadku.
                        break;
                    // Inne słowo.
                    default:
                        // Błąd.
                        found.Add(new(number, $"Nie znam słowa „{keyword.Groups[1].Value}:”. Użyj „wyjście:”, „wejście:” albo „policz:”."));
                        // Koniec przypadku.
                        break;
                }

                // Następna linia.
                continue;
            }

            // Warunek początkowy uC(0) = … albo iL(0) = ….
            Match initial = InitialPattern().Match(line);
            // Jest.
            if (initial.Success)
            {
                // Wartość.
                if (TryValue(initial.Groups[3].Value, number, found, out RationalFunction? value))
                {
                    // Zapamiętujemy.
                    initials.Add((initial.Groups[1].Value[0], initial.Groups[2].Value, value, number));
                }

                // Następna linia.
                continue;
            }

            // Wymuszenie e(t) = ….
            Match source = ForcingPattern().Match(line);
            // Jest.
            if (source.Success)
            {
                // Drugie wymuszenie.
                if (forcing is not null)
                {
                    // Błąd.
                    found.Add(new(number, $"Wymuszenie jest wpisane drugi raz (pierwsze w linii {forcing.Value.Line}). Zostaw jedno."));
                }
                // Funkcja czasu.
                else if (TimeExprParser.TryParse(source.Groups[2].Value, out TimeExpr? function, out ParseError? error))
                {
                    // Zapamiętujemy.
                    forcing = (source.Groups[1].Value, function, number);
                }
                // Zły wzór.
                else
                {
                    // Błąd z opisem parsera.
                    found.Add(new(number, $"Nie rozumiem wymuszenia „{source.Groups[2].Value.Trim()}”: {error.Message}"));
                }

                // Następna linia.
                continue;
            }

            // Wartość R = 2.
            Match assignment = ValuePattern().Match(line);
            // Jest.
            if (assignment.Success)
            {
                // Wartość.
                if (TryValue(assignment.Groups[2].Value, number, found, out RationalFunction? value))
                {
                    // Zapamiętujemy.
                    values.Add((assignment.Groups[1].Value, value, number));
                }

                // Następna linia.
                continue;
            }

            // Element R 1 2.
            Match part = PartPattern().Match(line);
            // Jest.
            if (part.Success)
            {
                // Element z linii.
                if (TryPart(part, number, found, out CircuitPart? created))
                {
                    // Zapamiętujemy.
                    parts.Add((created, number));
                }

                // Następna linia.
                continue;
            }

            // Niczego nie rozpoznano.
            found.Add(new(number, $"Nie rozumiem linii „{line}”. Element zapisz jako „R1 1 2” (nazwa i dwa węzły), wartość jako „R1 = 10”, wymuszenie jako „e(t) = 5”."));
        }

        // Wartości przypisane do elementów.
        foreach ((string name, RationalFunction value, int line) in values)
        {
            // Indeks elementu.
            int at = parts.FindIndex(entry => entry.Part.Name == name);
            // Brak elementu.
            if (at < 0)
            {
                // Błąd.
                found.Add(new(line, $"Wartość dla „{name}”, ale takiego elementu nie ma. Najpierw wpisz element, np. „{name} 1 2”."));
            }
            // Element bierny.
            else if (parts[at].Part is PassivePart passive)
            {
                // Wartość zero.
                if (value.IsZero)
                {
                    // Błąd.
                    found.Add(new(line, $"Wartość elementu „{name}” nie może być równa zero."));
                }
                // Nowa wartość.
                else
                {
                    // Element z wartością.
                    parts[at] = (passive with { Value = value }, parts[at].Line);
                }
            }
            // Źródło.
            else
            {
                // Błąd.
                found.Add(new(line, $"„{name}” to źródło: zamiast wartości wpisz wymuszenie, np. „{name}(t) = 5”."));
            }
        }

        // Wymuszenie przy źródle.
        if (forcing is { } given)
        {
            // Element o tej nazwie.
            CircuitPart? owner = parts.Select(entry => entry.Part).FirstOrDefault(entry => entry.Name == given.Name);
            // Nie jest źródłem.
            if (owner is not (VoltageSourcePart or CurrentSourcePart))
            {
                // Błąd.
                found.Add(new(given.Line, $"Wymuszenie „{given.Name}(t)” nie należy do żadnego źródła. Wpisz źródło, np. „{given.Name} 1 0”, albo popraw nazwę."));
            }
            // Wymuszenie wybiera wejście.
            else if (input is null)
            {
                // Wejściem jest to źródło.
                input = given.Name;
            }
        }

        // Warunki początkowe.
        ImmutableSortedDictionary<string, RationalFunction>.Builder initialValues = ImmutableSortedDictionary.CreateBuilder<string, RationalFunction>(StringComparer.Ordinal);
        // Każdy warunek.
        foreach ((char kind, string name, RationalFunction value, int line) in initials)
        {
            // Element.
            CircuitPart? owner = parts.Select(entry => entry.Part).FirstOrDefault(entry => entry.Name == name);
            // Napięcie kondensatora albo prąd cewki.
            bool fits = (kind == 'u' && owner is CapacitorPart) || (kind == 'i' && owner is InductorPart);
            // Nie pasuje.
            if (!fits)
            {
                // Błąd.
                found.Add(new(line, $"Warunek „{kind}{name}(0)” nie pasuje: podaje się napięcie kondensatora (uC(0) = …) albo prąd cewki (iL(0) = …)."));
            }
            // Drugi raz.
            else if (initialValues.ContainsKey(name))
            {
                // Błąd.
                found.Add(new(line, $"Warunek początkowy dla „{name}” jest wpisany dwa razy. Zostaw jeden."));
            }
            // Dobry.
            else
            {
                // Zapamiętujemy.
                initialValues[name] = value;
            }
        }

        // Obwód.
        Circuit circuit = Circuit.Of(parts.Select(entry => entry.Part), output, input);
        // Błędy samego obwodu (tylko gdy linie są poprawne, żeby nie mnożyć komunikatów).
        if (found.Count == 0)
        {
            // Każdy błąd obwodu.
            found.AddRange(circuit.Validate().Select(message => new CircuitScriptError(0, message)));
        }

        // Błędy posortowane po linii.
        errors = [.. found.OrderBy(error => error.Line)];
        // Są błędy.
        if (found.Count > 0)
        {
            // Brak zadania.
            return null;
        }

        // Pytania domyślne: równanie i transmitancja, z wymuszeniem także odpowiedź.
        CircuitQuestion asked = questions ?? (CircuitQuestion.Equation | CircuitQuestion.Transfer | (forcing is null ? CircuitQuestion.None : CircuitQuestion.Response));
        // Zadanie.
        return new CircuitTask(circuit, forcing?.Function, initialValues.ToImmutable(), asked);
    }

    /// <summary>The task as text in the canonical form (parts, values, input, output, initial values, questions).</summary>
    // Zapis zadania jako tekst.
    public static string Print(CircuitTask task)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Budowany tekst.
        StringBuilder text = new();
        // Każdy element.
        foreach (CircuitPart part in task.Circuit.Parts)
        {
            // Nazwa i węzły.
            text.Append(part.Name).Append(' ').Append(part.Plus).Append(' ').Append(part.Minus).Append('\n');
        }

        // Wartości podane liczbami (symbol nazwy pomijamy).
        foreach (PassivePart part in task.Circuit.Parts.OfType<PassivePart>().Where(part => !IsOwnSymbol(part)))
        {
            // R = 2.
            text.Append(part.Name).Append(" = ").Append(part.Value).Append('\n');
        }

        // Wejście jawnie, gdy nie wynika z wymuszenia.
        if (task.Circuit.Input is { } input && task.Forcing is null)
        {
            // wejście: e.
            text.Append("wejście: ").Append(input).Append('\n');
        }

        // Wymuszenie przy źródle wejściowym.
        if (task.Forcing is { } forcing && task.Circuit.InputSource is { } source)
        {
            // e(t) = ….
            text.Append(source.Name).Append("(t) = ").Append(forcing).Append('\n');
        }

        // Wyjście.
        if (task.Circuit.Output is { } output)
        {
            // wyjście: u(C).
            text.Append("wyjście: ").Append(OutputText(output)).Append('\n');
        }

        // Warunki początkowe w kolejności nazw.
        foreach ((string name, RationalFunction value) in task.InitialValues)
        {
            // uC(0) = 1 albo iL(0) = 1.
            text.Append(task.Circuit.Find(name) is InductorPart ? 'i' : 'u').Append(name).Append("(0) = ").Append(value).Append('\n');
        }

        // Pytania.
        text.Append("policz: ").Append(QuestionsText(task.Questions)).Append('\n');
        // Tekst.
        return text.ToString();
    }

    // Wyjście jako tekst: u(C), i(L), u(2,0).
    private static string OutputText(CircuitOutput output) => output.Kind switch
    {
        // Napięcie elementu.
        OutputKind.PartVoltage => $"u({output.Part})",
        // Prąd elementu.
        OutputKind.PartCurrent => $"i({output.Part})",
        // Napięcie między węzłami.
        _ => $"u({output.Plus},{output.Minus})",
    };

    // Pytania jako lista słów.
    private static string QuestionsText(CircuitQuestion questions)
    {
        // Słowa.
        List<string> words = [];
        // Równanie.
        if (questions.HasFlag(CircuitQuestion.Equation))
        {
            // Dopisujemy.
            words.Add("równanie");
        }

        // Transmitancja.
        if (questions.HasFlag(CircuitQuestion.Transfer))
        {
            // Dopisujemy.
            words.Add("transmitancja");
        }

        // Odpowiedź.
        if (questions.HasFlag(CircuitQuestion.Response))
        {
            // Dopisujemy.
            words.Add("odpowiedź");
        }

        // Równania stanu.
        if (questions.HasFlag(CircuitQuestion.StateSpace))
        {
            // Dopisujemy.
            words.Add("stan");
        }

        // Lista po przecinku.
        return string.Join(", ", words);
    }

    // Czy wartość elementu to symbol jego nazwy (nie trzeba jej zapisywać).
    private static bool IsOwnSymbol(PassivePart part) =>
        Symbol.TryCreate(part.Name, out Symbol? symbol, out _) && part.Value == RationalFunction.Of(symbol);

    // Odczyt wyjścia: uC, u_C, u(C), i(L), u(2,0).
    private static CircuitOutput? ParseOutput(string text)
    {
        // Napięcie między węzłami.
        Match nodes = NodeOutputPattern().Match(text);
        // Jest.
        if (nodes.Success)
        {
            // u(2,0).
            return CircuitOutput.Between(int.Parse(nodes.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), int.Parse(nodes.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        // Element.
        Match part = PartOutputPattern().Match(text);
        // Nie pasuje.
        if (!part.Success)
        {
            // Brak.
            return null;
        }

        // Nazwa w nawiasie albo po literze.
        string name = part.Groups[2].Success ? part.Groups[2].Value : part.Groups[3].Value;
        // Napięcie albo prąd.
        return part.Groups[1].Value == "u" ? CircuitOutput.VoltageOf(name) : CircuitOutput.CurrentOf(name);
    }

    // Odczyt pytań z listy słów.
    private static CircuitQuestion ParseQuestions(string text, int line, List<CircuitScriptError> found)
    {
        // Wynik.
        CircuitQuestion questions = CircuitQuestion.None;
        // Każde słowo.
        foreach (string raw in text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // Bez polskich znaków.
            string word = Plain(raw);
            // Równanie stanu (przed „równanie”, bo zaczyna się tak samo).
            if (word.Contains("stan", StringComparison.Ordinal))
            {
                // Dopisujemy.
                questions |= CircuitQuestion.StateSpace;
            }
            // Równanie.
            else if (word.StartsWith("rownani", StringComparison.Ordinal))
            {
                // Dopisujemy.
                questions |= CircuitQuestion.Equation;
            }
            // Transmitancja.
            else if (word.StartsWith("transmitanc", StringComparison.Ordinal))
            {
                // Dopisujemy.
                questions |= CircuitQuestion.Transfer;
            }
            // Odpowiedź (także „napięcia”, „przebieg”).
            else if (word.StartsWith("odpowied", StringComparison.Ordinal) || word.StartsWith("napiec", StringComparison.Ordinal) || word.StartsWith("przebieg", StringComparison.Ordinal))
            {
                // Dopisujemy.
                questions |= CircuitQuestion.Response;
            }
            // Nieznane.
            else
            {
                // Błąd.
                found.Add(new(line, $"Nie wiem, co policzyć: „{raw}”. Wpisz: równanie, transmitancja, odpowiedź, stan."));
            }
        }

        // Pytania.
        return questions;
    }

    // Element z dopasowanej linii; rodzaj z pierwszej litery nazwy.
    private static bool TryPart(Match match, int line, List<CircuitScriptError> found, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out CircuitPart? part)
    {
        // Na start brak.
        part = null;
        // Nazwa.
        string name = match.Groups[1].Value;
        // Węzeł „+”.
        int plus = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        // Węzeł „−”.
        int minus = int.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
        // Wartość w tej samej linii (opcjonalna).
        RationalFunction? value = null;
        // Jest tekst wartości, ale błędny.
        if (match.Groups[4].Success && !TryValue(match.Groups[4].Value, line, found, out value))
        {
            // Błąd już zapisany.
            return false;
        }

        // Tworzenie może się nie udać (np. zła nazwa jako symbol).
        try
        {
            // Rodzaj z pierwszej litery.
            part = name[0] switch
            {
                // Rezystor.
                'R' => new ResistorPart(name, plus, minus, value),
                // Cewka.
                'L' => new InductorPart(name, plus, minus, value),
                // Kondensator.
                'C' => new CapacitorPart(name, plus, minus, value),
                // Źródło napięcia.
                'e' or 'E' when value is null => new VoltageSourcePart(name, plus, minus),
                // Źródło prądu.
                'j' or 'J' when value is null => new CurrentSourcePart(name, plus, minus),
                // Inne.
                _ => null,
            };
        }
        // Błąd elementu.
        catch (ArgumentException exception)
        {
            // Komunikat elementu.
            found.Add(new(line, exception.Message.Split(" (Parameter", StringSplitOptions.None)[0]));
            // Brak elementu.
            return false;
        }

        // Nieznany rodzaj.
        if (part is null)
        {
            // Błąd.
            found.Add(new(line, name[0] is 'e' or 'E' or 'j' or 'J'
                ? $"Źródło „{name}” nie ma wartości: wpisz wymuszenie osobno, np. „{name}(t) = 5”."
                : $"Nie wiem, jaki to element „{name}”: nazwa musi zaczynać się od R (rezystor), L (cewka), C (kondensator), e (źródło napięcia) albo j (źródło prądu)."));
        }

        // Czy się udało.
        return part is not null;
    }

    // Wartość liczbowa albo wyrażenie z parametrami.
    private static bool TryValue(string text, int line, List<CircuitScriptError> found, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out RationalFunction? value)
    {
        // Odczyt może się nie udać.
        try
        {
            // Wartość.
            value = BlockValues.Parse(text.Trim());
            // Sukces.
            return true;
        }
        // Zła wartość.
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException)
        {
            // Błąd.
            found.Add(new(line, $"Nie rozumiem wartości „{text.Trim()}”. Wpisz liczbę (10, 1/2, 0.5) albo symbol (R, u0)."));
            // Brak wartości.
            value = null;
            // Porażka.
            return false;
        }
    }

    // Linia bez komentarza od # albo //.
    private static string StripComment(string line)
    {
        // Pozycja #.
        int hash = line.IndexOf('#', StringComparison.Ordinal);
        // Pozycja //.
        int slashes = line.IndexOf("//", StringComparison.Ordinal);
        // Wcześniejszy z nich.
        int cut = (hash, slashes) switch
        {
            // Brak obu.
            ( < 0, < 0) => -1,
            // Tylko //.
            ( < 0, _) => slashes,
            // Tylko #.
            (_, < 0) => hash,
            // Oba: wcześniejszy.
            _ => Math.Min(hash, slashes),
        };
        // Linia do komentarza.
        return cut < 0 ? line : line[..cut];
    }

    // Słowo małymi literami bez polskich znaków.
    private static string Plain(string word) =>
        new([.. word.ToLowerInvariant().Select(letter => letter switch { 'ą' => 'a', 'ć' => 'c', 'ę' => 'e', 'ł' => 'l', 'ń' => 'n', 'ó' => 'o', 'ś' => 's', 'ź' or 'ż' => 'z', _ => letter })]);

    // Słowo z dwukropkiem: wyjście: …
    [GeneratedRegex(@"^(\p{L}+)\s*:\s*(.*)$")]
    private static partial Regex KeywordPattern();

    // Warunek początkowy: uC(0) = 1, iL(0+) = 0, u_C(0⁺) = 1.
    [GeneratedRegex(@"^([ui])_?([A-Za-z][A-Za-z0-9_]*)\s*\(\s*0\s*[+\-⁺⁻]?\s*\)\s*=\s*(.+)$")]
    private static partial Regex InitialPattern();

    // Wymuszenie: e(t) = ….
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*\(\s*t\s*\)\s*=\s*(.+)$")]
    private static partial Regex ForcingPattern();

    // Wartość: R1 = 10.
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*=\s*(.+)$")]
    private static partial Regex ValuePattern();

    // Element: R1 1 2 [wartość].
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s+(\d+)\s+(\d+)(?:\s+(.+))?$")]
    private static partial Regex PartPattern();

    // Wyjście między węzłami: u(2,0).
    [GeneratedRegex(@"^u\s*\(\s*(\d+)\s*,\s*(\d+)\s*\)$")]
    private static partial Regex NodeOutputPattern();

    // Wyjście elementu: uC, u_C, u(C), i(L).
    [GeneratedRegex(@"^([ui])(?:\s*\(\s*([A-Za-z][A-Za-z0-9_]*)\s*\)|_?([A-Za-z][A-Za-z0-9_]*))$")]
    private static partial Regex PartOutputPattern();
}
