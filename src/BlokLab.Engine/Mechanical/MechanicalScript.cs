// Biblioteki: kolekcje, tekst, wyrażenia regularne, algebra i zapis funkcji czasu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The text notation of a mechanical system (MEC-003): <c>k 0 h2</c> (a spring from the wall to the point h2), <c>b h1 0</c>,
/// <c>m h2</c>, an optional value after the points (<c>k1 h1 h2 k</c>), values <c>k = 3</c> (of a part or of a parameter such as
/// the arm l), <c>wejście: x</c>, <c>wejście: v(u)</c>, <c>wejście: F(h)</c>, <c>wyjście: y, v(h), φ(y, l), F(k)</c>, the forcing
/// <c>x(t) = 2*t</c>, zero initial values <c>h(0) = 0</c> and <c>policz: równanie, transmitancja, odpowiedź, stan</c>.
/// </summary>
// Zapis tekstowy układu mechanicznego: czytanie i drukowanie.
public static partial class MechanicalScript
{
    /// <summary>Reads a task; returns null and the Polish mistakes with their lines when the text is not correct.</summary>
    // Czyta zadanie z tekstu.
    public static MechanicalTask? Parse(string text, out ImmutableArray<MechanicalScriptError> errors)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Znalezione błędy.
        List<MechanicalScriptError> found = [];
        // Elementy z numerami linii.
        List<(MechanicalPart Part, int Line)> parts = [];
        // Wartości „nazwa = wartość”.
        List<(string Name, RationalFunction Value, int Line)> values = [];
        // Wymuszenie.
        (string Name, TimeExpr Function, int Line)? forcing = null;
        // Wejście i jego linia.
        (MechanicalInput Input, int Line)? input = null;
        // Wyjścia.
        List<MechanicalOutput> outputs = [];
        // Pytania (null: domyślne).
        MechanicalQuestion? questions = null;
        // Linie tekstu.
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        // Każda linia.
        for (int index = 0; index < lines.Length; index++)
        {
            // Numer linii od 1.
            int number = index + 1;
            // Linia bez komentarza.
            string line = StripComment(lines[index]).Trim();
            // Pusta linia.
            if (line.Length == 0)
            {
                // Pomijamy.
                continue;
            }

            // Słowo kluczowe z dwukropkiem.
            Match keyword = KeywordPattern().Match(line);
            // Wejście, wyjście albo pytania.
            if (keyword.Success)
            {
                // Słowo bez polskich znaków.
                string key = Plain(keyword.Groups[1].Value);
                // Reszta linii.
                string rest = keyword.Groups[2].Value.Trim();
                // Rodzaj słowa.
                switch (key)
                {
                    // Wejście.
                    case "wejscie":
                        // Drugie wejście.
                        if (input is not null)
                        {
                            // Komunikat.
                            found.Add(new(number, $"Wejście jest wpisane drugi raz (pierwsze w linii {input.Value.Line}). Układ ma jedno wejście."));
                        }
                        // Poprawne wejście.
                        else if (ParseInput(rest) is { } parsed)
                        {
                            // Zapamiętujemy.
                            input = (parsed, number);
                        }
                        // Niezrozumiałe.
                        else
                        {
                            // Komunikat.
                            found.Add(new(number, $"Nie rozumiem wejścia „{rest}”. Wpisz punkt z zadanym przemieszczeniem (x), prędkość punktu (v(u)) albo siłę w punkcie (F(h))."));
                        }

                        // Koniec przypadku.
                        break;
                    // Wyjścia.
                    case "wyjscie":
                        // Każde wyjście osobno.
                        foreach (string piece in SplitTopLevel(rest))
                        {
                            // Czytamy wyjście.
                            if (TryOutput(piece, number, found, out MechanicalOutput? output))
                            {
                                // Dodajemy.
                                outputs.Add(output);
                            }
                        }

                        // Koniec przypadku.
                        break;
                    // Pytania.
                    case "policz":
                        // Czytamy.
                        questions = ParseQuestions(rest, number, found);
                        // Koniec przypadku.
                        break;
                    // Inne słowo.
                    default:
                        // Komunikat.
                        found.Add(new(number, $"Nie znam słowa „{keyword.Groups[1].Value}:”. Użyj „wejście:”, „wyjście:” albo „policz:”."));
                        // Koniec przypadku.
                        break;
                }

                // Następna linia.
                continue;
            }

            // Warunek początkowy „h(0) = 0”.
            Match initial = InitialPattern().Match(line);
            // Warunek.
            if (initial.Success)
            {
                // Tylko zero.
                if (TryValue(initial.Groups[2].Value, number, found, out RationalFunction? value) && !value.IsZero)
                {
                    // Komunikat.
                    found.Add(new(number, $"Układy mechaniczne liczymy przy zerowych warunkach początkowych, jak na zajęciach. Wpisz „{initial.Groups[1].Value}(0) = 0” albo usuń tę linię."));
                }

                // Następna linia.
                continue;
            }

            // Wymuszenie „x(t) = …”.
            Match source = ForcingPattern().Match(line);
            // Wymuszenie.
            if (source.Success)
            {
                // Drugie wymuszenie.
                if (forcing is not null)
                {
                    // Komunikat.
                    found.Add(new(number, $"Wymuszenie jest wpisane drugi raz (pierwsze w linii {forcing.Value.Line}). Zostaw jedno."));
                }
                // Poprawny wzór.
                else if (TimeExprParser.TryParse(source.Groups[2].Value, out TimeExpr? function, out ParseError? error))
                {
                    // Zapamiętujemy.
                    forcing = (source.Groups[1].Value, function, number);
                }
                // Zły wzór.
                else
                {
                    // Komunikat.
                    found.Add(new(number, $"Nie rozumiem wymuszenia „{source.Groups[2].Value.Trim()}”: {error.Message}"));
                }

                // Następna linia.
                continue;
            }

            // Wartość „k = 3”.
            Match assignment = ValuePattern().Match(line);
            // Wartość.
            if (assignment.Success)
            {
                // Czytamy wartość.
                if (TryValue(assignment.Groups[2].Value, number, found, out RationalFunction? value))
                {
                    // Zapamiętujemy.
                    values.Add((assignment.Groups[1].Value, value, number));
                }

                // Następna linia.
                continue;
            }

            // Element.
            if (TryPart(line, number, found, out MechanicalPart? part))
            {
                // Dodajemy.
                parts.Add((part, number));
            }
        }

        // Najpierw wartości elementów.
        foreach ((string name, RationalFunction value, int line) in values)
        {
            // Element o tej nazwie.
            int at = parts.FindIndex(entry => entry.Part.Name == name);
            // Nie element: parametr, później.
            if (at < 0)
            {
                // Następna wartość.
                continue;
            }

            // Zero nie ma sensu.
            if (value.IsZero)
            {
                // Komunikat.
                found.Add(new(line, $"Wartość elementu „{name}” nie może być równa zero. Usuń element, jeśli go nie ma."));
            }
            // Poprawna.
            else
            {
                // Nowa wartość.
                parts[at] = (parts[at].Part with { Value = value }, parts[at].Line);
            }
        }

        // Parametry podstawiane we wszystkich wartościach.
        Dictionary<Symbol, RationalFunction> parameters = [];
        // Pozostałe wartości to parametry.
        foreach ((string name, RationalFunction value, int line) in values.Where(entry => !parts.Any(part => part.Part.Name == entry.Name)))
        {
            // Parametr występujący w wartościach albo w ramieniu.
            if (Symbol.TryCreate(name, out Symbol? symbol, out _) && (parts.Any(entry => entry.Part.Value.Variables.Contains(symbol)) || outputs.Any(output => output.Arm?.Variables.Contains(symbol) == true)))
            {
                // Drugi raz ten sam parametr.
                if (!parameters.TryAdd(symbol, value))
                {
                    // Komunikat.
                    found.Add(new(line, $"Wartość „{name}” jest wpisana dwa razy. Zostaw jedną."));
                }
            }
            // Nieznana nazwa.
            else
            {
                // Komunikat.
                found.Add(new(line, $"Wartość dla „{name}”, ale nie ma takiego elementu ani parametru. Najpierw wpisz element, np. „{name} 0 h”."));
            }
        }

        // Podstawiamy parametry.
        if (parameters.Count > 0)
        {
            // Wartości elementów.
            parts = [.. parts.Select(entry => (entry.Part with { Value = entry.Part.Value.SubstituteAll(parameters) }, entry.Line))];
            // Ramiona wyjść.
            outputs = [.. outputs.Select(output => output.Arm is { } arm ? output with { Arm = arm.SubstituteAll(parameters) } : output)];
        }

        // Wejście z wymuszenia.
        MechanicalInput? chosen = input?.Input;
        // Wymuszenie podane.
        if (forcing is { } given)
        {
            // Bez wejścia: wymuszenie przemieszczenia punktu.
            if (chosen is null && parts.Any(entry => entry.Part.Touches(given.Name)))
            {
                // Wejście z nazwy wymuszenia.
                chosen = new MechanicalInput(MechanicalInputKind.Displacement, given.Name, given.Name);
            }
            // Bez wejścia i bez punktu.
            else if (chosen is null)
            {
                // Komunikat.
                found.Add(new(given.Line, $"Wymuszenie „{given.Name}(t)” nie należy do żadnego punktu. Wpisz wejście, np. „wejście: {given.Name}” albo „wejście: F(h)”."));
            }
            // Nazwa nie pasuje do wejścia.
            else if (given.Name != chosen.Name)
            {
                // Komunikat.
                found.Add(new(given.Line, $"Wymuszenie „{given.Name}(t)” nie pasuje do wejścia „{chosen.Notation}”. Wpisz „{chosen.Name}(t) = …”."));
            }
        }

        // Układ.
        MechanicalSystem system = MechanicalSystem.Of(parts.Select(entry => entry.Part), chosen, outputs);
        // Błędy układu tylko przy poprawnym zapisie.
        if (found.Count == 0)
        {
            // Dodajemy.
            found.AddRange(system.Validate().Select(message => new MechanicalScriptError(0, message)));
        }

        // Błędy w kolejności linii.
        errors = [.. found.OrderBy(error => error.Line)];
        // Są błędy.
        if (found.Count > 0)
        {
            // Brak zadania.
            return null;
        }

        // Domyślne pytania.
        MechanicalQuestion asked = questions ?? (MechanicalQuestion.Equation | MechanicalQuestion.Transfer | (forcing is null ? MechanicalQuestion.None : MechanicalQuestion.Response));
        // Zadanie.
        return new MechanicalTask(system, forcing?.Function, asked);
    }

    /// <summary>Writes a task as text that <see cref="Parse"/> reads back to the same task.</summary>
    // Drukuje zadanie.
    public static string Print(MechanicalTask task)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Tekst.
        StringBuilder text = new();
        // Każdy element.
        foreach (MechanicalPart part in task.System.Parts)
        {
            // Nazwa i punkty.
            text.Append(part.Name).Append(' ').AppendJoin(' ', part.Points);
            // Wartość inna niż symbol z nazwy.
            if (!IsOwnSymbol(part))
            {
                // Wartość po punktach.
                text.Append(' ').Append(part.Value);
            }

            // Koniec linii.
            text.Append('\n');
        }

        // Wejście.
        if (task.System.Input is { } input)
        {
            // Zapis wejścia.
            text.Append("wejście: ").Append(input.Notation).Append('\n');
            // Wymuszenie.
            if (task.Forcing is { } forcing)
            {
                // Zapis wymuszenia.
                text.Append(input.Name).Append("(t) = ").Append(forcing).Append('\n');
            }
        }

        // Wyjścia.
        if (!task.System.Outputs.IsEmpty)
        {
            // Zapis wyjść.
            text.Append("wyjście: ").AppendJoin(", ", task.System.Outputs.Select(output => output.Notation)).Append('\n');
        }

        // Pytania.
        text.Append("policz: ").Append(QuestionsText(task.Questions)).Append('\n');
        // Tekst.
        return text.ToString();
    }

    // Pytania jako słowa.
    private static string QuestionsText(MechanicalQuestion questions)
    {
        // Słowa.
        List<string> words = [];
        // Równanie.
        if (questions.HasFlag(MechanicalQuestion.Equation))
        {
            // Słowo.
            words.Add("równanie");
        }

        // Transmitancja.
        if (questions.HasFlag(MechanicalQuestion.Transfer))
        {
            // Słowo.
            words.Add("transmitancja");
        }

        // Odpowiedź.
        if (questions.HasFlag(MechanicalQuestion.Response))
        {
            // Słowo.
            words.Add("odpowiedź");
        }

        // Równania stanu.
        if (questions.HasFlag(MechanicalQuestion.StateSpace))
        {
            // Słowo.
            words.Add("stan");
        }

        // Słowa po przecinku.
        return string.Join(", ", words);
    }

    // Czy wartość to symbol z nazwy elementu.
    private static bool IsOwnSymbol(MechanicalPart part) =>
        // Symbol z nazwy równy wartości.
        Symbol.TryCreate(part.Name, out Symbol? symbol, out _) && part.Value == RationalFunction.Of(symbol);

    // Czyta wejście.
    private static MechanicalInput? ParseInput(string text)
    {
        // Sam punkt: przemieszczenie.
        if (PointPattern().IsMatch(text) && text != MechanicalSystem.Wall)
        {
            // Przemieszczenie punktu.
            return new MechanicalInput(MechanicalInputKind.Displacement, text, text);
        }

        // Nazwa z punktem w nawiasie.
        Match call = CallPattern().Match(text);
        // Niezrozumiałe.
        if (!call.Success)
        {
            // Brak.
            return null;
        }

        // Nazwa i punkt.
        (string name, string point) = (call.Groups[1].Value, call.Groups[2].Value.Trim());
        // Prędkość albo siła.
        return name == "v"
            // Prędkość punktu.
            ? new MechanicalInput(MechanicalInputKind.Velocity, point, "v")
            // Siła w punkcie.
            : new MechanicalInput(MechanicalInputKind.Force, point, name);
    }

    // Czyta jedno wyjście.
    private static bool TryOutput(string text, int line, List<MechanicalScriptError> found, [NotNullWhen(true)] out MechanicalOutput? output)
    {
        // Sam punkt.
        if (PointPattern().IsMatch(text))
        {
            // Przemieszczenie.
            output = MechanicalOutput.DisplacementOf(text);
            // Udało się.
            return true;
        }

        // Nazwa z nawiasem.
        Match call = CallPattern().Match(text);
        // Argumenty w nawiasie.
        string[] arguments = call.Success ? [.. SplitTopLevel(call.Groups[2].Value)] : [];
        // Rodzaj wyjścia.
        string kind = call.Success ? Plain(call.Groups[1].Value) : string.Empty;
        // Prędkość.
        if (kind == "v" && arguments is [{ } point] && PointPattern().IsMatch(point))
        {
            // Wyjście.
            output = MechanicalOutput.VelocityOf(point);
            // Udało się.
            return true;
        }

        // Siła w elemencie.
        if (kind == "f" && arguments is [{ } part] && PointPattern().IsMatch(part))
        {
            // Wyjście.
            output = MechanicalOutput.ForceIn(part);
            // Udało się.
            return true;
        }

        // Kąt pręta z ramieniem.
        if (kind is "φ" or "fi" or "phi" && arguments is [{ } end, { } arm] && PointPattern().IsMatch(end))
        {
            // Ramię.
            if (!TryValue(arm, line, found, out RationalFunction? value))
            {
                // Błąd już zapisany.
                output = null;
                // Nie udało się.
                return false;
            }

            // Wyjście.
            output = MechanicalOutput.AngleAt(end, value);
            // Udało się.
            return true;
        }

        // Komunikat.
        found.Add(new(line, $"Nie rozumiem wyjścia „{text}”. Wpisz przemieszczenie punktu (y), prędkość (v(h)), kąt pręta (φ(y, l)) albo siłę w elemencie (F(k))."));
        // Brak wyjścia.
        output = null;
        // Nie udało się.
        return false;
    }

    // Czyta pytania.
    private static MechanicalQuestion ParseQuestions(string text, int line, List<MechanicalScriptError> found)
    {
        // Pytania.
        MechanicalQuestion questions = MechanicalQuestion.None;
        // Każde słowo.
        foreach (string raw in text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // Słowo bez polskich znaków.
            string word = Plain(raw);
            // Równania stanu.
            if (word.Contains("stan", StringComparison.Ordinal))
            {
                // Pytanie.
                questions |= MechanicalQuestion.StateSpace;
            }
            // Równanie ruchu.
            else if (word.StartsWith("rownani", StringComparison.Ordinal))
            {
                // Pytanie.
                questions |= MechanicalQuestion.Equation;
            }
            // Transmitancja.
            else if (word.StartsWith("transmitanc", StringComparison.Ordinal))
            {
                // Pytanie.
                questions |= MechanicalQuestion.Transfer;
            }
            // Odpowiedź, przebieg albo siła.
            else if (word.StartsWith("odpowied", StringComparison.Ordinal) || word.StartsWith("przebieg", StringComparison.Ordinal) || word.StartsWith("sil", StringComparison.Ordinal))
            {
                // Pytanie.
                questions |= MechanicalQuestion.Response;
            }
            // Nieznane słowo.
            else
            {
                // Komunikat.
                found.Add(new(line, $"Nie wiem, co policzyć: „{raw}”. Wpisz: równanie, transmitancja, odpowiedź, stan."));
            }
        }

        // Pytania.
        return questions;
    }

    // Czyta element: nazwa, punkty i opcjonalna wartość.
    private static bool TryPart(string line, int number, List<MechanicalScriptError> found, [NotNullWhen(true)] out MechanicalPart? part)
    {
        // Brak elementu.
        part = null;
        // Słowa linii.
        string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        // Nazwa.
        string name = words[0];
        // Rodzaj z pierwszej litery.
        char kind = NamePattern().IsMatch(name) ? name[0] : '?';
        // Liczba punktów.
        int points = kind == 'm' ? 1 : 2;
        // Nieznany rodzaj.
        if (kind is not ('k' or 'b' or 'm'))
        {
            // Komunikat.
            found.Add(new(number, $"Nie rozumiem linii „{line}”. Element zapisz jako „k 0 h” (sprężyna między ścianą 0 a punktem h), „b h 0” (tłumik) albo „m h” (masa w punkcie h); nazwa zaczyna się od k, b albo m."));
            // Nie udało się.
            return false;
        }

        // Za mało punktów albo zła nazwa punktu.
        if (words.Length <= points || words[1..(points + 1)].Any(point => !PointPattern().IsMatch(point)))
        {
            // Komunikat.
            found.Add(new(number, kind == 'm'
                // Masa.
                ? $"Masa „{name}” potrzebuje punktu, np. „{name} h”."
                // Sprężyna albo tłumik.
                : $"Element „{name}” potrzebuje dwóch punktów, np. „{name} 0 h” (0 to ściana)."));
            // Nie udało się.
            return false;
        }

        // Wartość: reszta linii albo symbol z nazwy.
        RationalFunction value;
        // Wartość podana.
        if (words.Length > points + 1)
        {
            // Czytamy.
            if (!TryValue(string.Join(' ', words[(points + 1)..]), number, found, out RationalFunction? given))
            {
                // Nie udało się.
                return false;
            }

            // Wartość.
            value = given;
        }
        // Symbol z nazwy.
        else if (Symbol.TryCreate(name, out Symbol? symbol, out string? error))
        {
            // Wartość.
            value = RationalFunction.Of(symbol);
        }
        // Nazwa nie jest symbolem.
        else
        {
            // Komunikat.
            found.Add(new(number, $"Nazwa „{name}” nie może być symbolem wartości ({error}). Wpisz wartość po punktach albo zmień nazwę."));
            // Nie udało się.
            return false;
        }

        // Element według rodzaju.
        part = kind switch
        {
            // Sprężyna.
            'k' => new SpringPart(name, words[1], words[2], value),
            // Tłumik.
            'b' => new DamperPart(name, words[1], words[2], value),
            // Masa.
            _ => new MassPart(name, words[1], value),
        };
        // Udało się.
        return true;
    }

    // Czyta wartość.
    private static bool TryValue(string text, int line, List<MechanicalScriptError> found, [NotNullWhen(true)] out RationalFunction? value)
    {
        // Próba.
        try
        {
            // Wartość.
            value = BlockValues.Parse(text.Trim());
            // Udało się.
            return true;
        }
        // Zły zapis.
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException)
        {
            // Komunikat.
            found.Add(new(line, $"Nie rozumiem wartości „{text.Trim()}”. Wpisz liczbę (3, 1/2, 0.5) albo symbol (k, m1, l)."));
            // Brak wartości.
            value = null;
            // Nie udało się.
            return false;
        }
    }

    // Dzieli tekst po przecinkach poza nawiasami.
    private static IEnumerable<string> SplitTopLevel(string text)
    {
        // Głębokość nawiasów.
        int depth = 0;
        // Początek kawałka.
        int start = 0;
        // Każdy znak.
        for (int index = 0; index < text.Length; index++)
        {
            // Nawias otwierający.
            if (text[index] == '(')
            {
                // Głębiej.
                depth++;
            }
            // Nawias zamykający.
            else if (text[index] == ')')
            {
                // Płycej.
                depth--;
            }
            // Przecinek na wierzchu.
            else if (text[index] == ',' && depth == 0)
            {
                // Kawałek.
                yield return text[start..index].Trim();
                // Następny początek.
                start = index + 1;
            }
        }

        // Ostatni kawałek, jeśli niepusty.
        if (text[start..].Trim() is { Length: > 0 } last)
        {
            // Kawałek.
            yield return last;
        }
    }

    // Usuwa komentarz (# albo //).
    private static string StripComment(string line)
    {
        // Miejsce #.
        int hash = line.IndexOf('#', StringComparison.Ordinal);
        // Miejsce //.
        int slashes = line.IndexOf("//", StringComparison.Ordinal);
        // Wcześniejsze z nich.
        int cut = (hash, slashes) switch
        {
            // Brak komentarza.
            ( < 0, < 0) => -1,
            // Tylko //.
            ( < 0, _) => slashes,
            // Tylko #.
            (_, < 0) => hash,
            // Oba: wcześniejszy.
            _ => Math.Min(hash, slashes),
        };
        // Linia bez komentarza.
        return cut < 0 ? line : line[..cut];
    }

    // Słowo małymi literami bez polskich znaków.
    private static string Plain(string word) =>
        // Zamiana liter.
        new([.. word.ToLowerInvariant().Select(letter => letter switch { 'ą' => 'a', 'ć' => 'c', 'ę' => 'e', 'ł' => 'l', 'ń' => 'n', 'ó' => 'o', 'ś' => 's', 'ź' or 'ż' => 'z', _ => letter })]);

    // Słowo kluczowe z dwukropkiem.
    [GeneratedRegex(@"^(\p{L}+)\s*:\s*(.*)$")]
    private static partial Regex KeywordPattern();

    // Warunek początkowy „h(0) = …”.
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*\(\s*0\s*[+\-⁺⁻]?\s*\)\s*=\s*(.+)$")]
    private static partial Regex InitialPattern();

    // Wymuszenie „x(t) = …”.
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*\(\s*t\s*\)\s*=\s*(.+)$")]
    private static partial Regex ForcingPattern();

    // Wartość „k = …”.
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*=\s*(.+)$")]
    private static partial Regex ValuePattern();

    // Nazwa elementu.
    [GeneratedRegex(@"^[kbm][A-Za-z0-9_]*$")]
    private static partial Regex NamePattern();

    // Nazwa punktu (0 to ściana).
    [GeneratedRegex(@"^(0|[A-Za-z][A-Za-z0-9_]*)$")]
    private static partial Regex PointPattern();

    // Nazwa z argumentami w nawiasie.
    [GeneratedRegex(@"^(\p{L}[\p{L}0-9_]*)\s*\(\s*(.+?)\s*\)$")]
    private static partial Regex CallPattern();
}
