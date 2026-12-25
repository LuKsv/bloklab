// Kolekcje niezmienne, ustawienia kultury; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw BlokScript.
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Parses BlokScript titles and element declarations.</summary>
// Czytanie tekstu BlokScript i budowa schematu; klasa statyczna.
public static class BlokScriptParser
{
    /// <summary>Reads title and declarations while ignoring other statement kinds handled by later parser stages.</summary>
    /// <exception cref="FormatException">A title or declaration is malformed, repeated, or contains an invalid name.</exception>
    // Czyta same deklaracje (tytuł, wejścia, wyjścia, sumatory, węzły, bloki).
    public static BlokScriptDeclarations ParseDeclarations(string source)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Tokeny.
        ImmutableArray<ScriptToken> tokens = BlokScriptTokenizer.Tokenize(source);
        // Linie tekstu.
        string[] lines = source.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
        // Wejścia.
        ImmutableArray<string>.Builder inputs = ImmutableArray.CreateBuilder<string>();
        // Wyjścia.
        ImmutableArray<string>.Builder outputs = ImmutableArray.CreateBuilder<string>();
        // Sumatory.
        ImmutableArray<string>.Builder sums = ImmutableArray.CreateBuilder<string>();
        // Węzły.
        ImmutableArray<string>.Builder branches = ImmutableArray.CreateBuilder<string>();
        // Bloki.
        ImmutableArray<string>.Builder blocks = ImmutableArray.CreateBuilder<string>();
        // Podane rodzaje deklaracji.
        HashSet<string> declared = new(StringComparer.Ordinal);
        // Wszystkie nazwy.
        HashSet<string> names = new(StringComparer.Ordinal);
        // Tytuł.
        string? title = null;
        // Linia tytułu.
        int titleLine = 0;
        // Bieżąca instrukcja.
        List<ScriptToken> statement = [];

        // Dla każdego tokenu…
        foreach (ScriptToken token in tokens)
        {
            // …koniec instrukcji…
            if (token.Kind is ScriptTokenKind.NewLine or ScriptTokenKind.Semicolon or ScriptTokenKind.End)
            {
                // …czytamy ją…
                ParseStatement(statement);
                // …nowa…
                statement.Clear();
            }
            // …inaczej…
            else
            {
                // …dodajemy token.
                statement.Add(token);
            }
        }

        // Deklaracje.
        return new BlokScriptDeclarations(title, inputs.ToImmutable(), outputs.ToImmutable(), sums.ToImmutable(), branches.ToImmutable(), blocks.ToImmutable());

        // Funkcja lokalna: czyta jedną instrukcję deklaracji.
        void ParseStatement(List<ScriptToken> parts)
        {
            // Nie zaczyna się słowem kluczowym…
            if (parts.Count == 0 || parts[0].Kind != ScriptTokenKind.Keyword)
            {
                // …pomijamy.
                return;
            }

            // Rodzaj deklaracji…
            string? category = parts[0].CanonicalValue switch
            {
                // …tytuł…
                "title" => "title",
                // …wejścia…
                "inputs" => "inputs",
                // …wyjścia…
                "outputs" => "outputs",
                // …sumatory…
                "sums" => "sums",
                // …węzły…
                "branches" => "branches",
                // …bloki…
                "blocks" => "blocks",
                // …inne (np. „oczekiwane”).
                _ => null,
            };
            // Nie deklaracja…
            if (category is null)
            {
                // …pomijamy.
                return;
            }

            // Słowo kluczowe.
            ScriptToken keyword = parts[0];
            // Brak dwukropka…
            if (parts.Count < 2 || parts[1].Kind != ScriptTokenKind.Colon)
            {
                // …błąd.
                throw Error(keyword, $"Po słowie „{keyword.Text}” brakuje dwukropka.");
            }

            // Tytuł…
            if (category == "title")
            {
                // …drugi raz…
                if (titleLine != 0)
                {
                    // …błąd…
                    throw Error(keyword, "Tytuł zadania można podać tylko raz.");
                }

                // …linia…
                titleLine = keyword.Line;
                // …tekst do końca linii…
                title = ReadTitle(lines[keyword.Line - 1], parts[1].Column);
                // …koniec.
                return;
            }

            // Drugi raz ta sama deklaracja…
            if (!declared.Add(category))
            {
                // …błąd.
                throw Error(keyword, $"Deklarację „{keyword.Text}:” można podać tylko raz.");
            }

            // Lista docelowa…
            ImmutableArray<string>.Builder destination = category switch
            {
                // …wejścia…
                "inputs" => inputs,
                // …wyjścia…
                "outputs" => outputs,
                // …sumatory…
                "sums" => sums,
                // …węzły…
                "branches" => branches,
                // …bloki…
                "blocks" => blocks,
                // …nieznana: błąd programu.
                _ => throw new InvalidOperationException("Unknown declaration category."),
            };

            // Pierwsza nazwa.
            int index = 2;
            // Brak nazw…
            if (index == parts.Count)
            {
                // …błąd.
                throw Error(keyword, $"Po deklaracji „{keyword.Text}:” wpisz co najmniej jedną nazwę.");
            }

            // Dla każdej nazwy…
            while (index < parts.Count)
            {
                // …token…
                ScriptToken nameToken = parts[index++];
                // …nie nazwa…
                if (nameToken.Kind != ScriptTokenKind.Name)
                {
                    // …błąd…
                    throw Error(nameToken, "W deklaracji oczekiwano nazwy elementu.");
                }

                // …zła nazwa albo „s”…
                if (!Symbol.TryCreate(nameToken.Text, out _, out string? nameError) || nameToken.Text == "s")
                {
                    // …komunikat…
                    string message = nameToken.Text == "s"
                        ? "Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Wybierz inną nazwę."
                        : nameError!;
                    // …błąd…
                    throw Error(nameToken, message);
                }

                // …powtórzona…
                if (!names.Add(nameToken.Text))
                {
                    // …błąd…
                    throw Error(nameToken, $"Nazwa „{nameToken.Text}” została zadeklarowana więcej niż raz.");
                }

                // …dodajemy…
                destination.Add(nameToken.Text);
                // …dalej jest coś…
                if (index < parts.Count)
                {
                    // …separator…
                    ScriptToken separator = parts[index++];
                    // …nie przecinek albo nic po nim…
                    if (separator.Kind != ScriptTokenKind.Comma || index == parts.Count)
                    {
                        // …błąd.
                        throw Error(separator, "Nazwy w deklaracji rozdziel przecinkami.");
                    }
                }
            }
        }
    }

    /// <summary>Parses element chains into a diagram, including sum signs and automatic pickoff nodes.</summary>
    /// <exception cref="FormatException">A chain is malformed or violates the BlokScript element rules.</exception>
    // Czyta schemat (błąd: FormatException ze wszystkimi komunikatami).
    public static Diagram Parse(string source)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Czytamy z błędami.
        BlokScriptParseResult result = ParseWithDiagnostics(source);
        // Są błędy…
        if (result.Diagram is null)
        {
            // …wyjątek.
            throw new FormatException(string.Join(Environment.NewLine, result.Errors.Select(error => error.Message)));
        }

        // Schemat.
        return result.Diagram;
    }

    /// <summary>Parses and validates the whole file, returning every error with its source location.</summary>
    // Czyta schemat i zbiera wszystkie błędy (po błędzie usuwa instrukcję i czyta dalej).
    public static BlokScriptParseResult ParseWithDiagnostics(string source)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Pozostały tekst.
        string remaining = source;
        // Błędy.
        List<BlokScriptDiagnostic> errors = [];
        // Schemat.
        Diagram? successfulDiagram = null;
        // Liczba błędów składni.
        int parseErrorCount = 0;
        // Licznik prób.
        int attempts = 0;
        // Najwyżej tyle prób, ile znaków…
        while (attempts++ <= source.Length + 1)
        {
            // …próbujemy…
            try
            {
                // …czytać…
                successfulDiagram = ParseCore(remaining);
                // …udało się.
                break;
            }
            // …błąd…
            catch (Exception exception) when (exception is FormatException or DiagramException)
            {
                // …liczymy…
                parseErrorCount++;
                // …miejsce…
                (int line, int column) = ParseLocation(exception.Message);
                // …komunikat…
                string message = CleanMessage(exception.Message);
                // …dodajemy…
                errors.Add(new BlokScriptDiagnostic("script.syntax", line, column, $"Linia {line}, kolumna {column}: {message}"));
                // …tekst bez błędnej instrukcji…
                string updated = RemoveStatement(remaining, line, column);
                // …bez zmian…
                if (updated == remaining)
                {
                    // …koniec…
                    break;
                }

                // …dalej z nowym tekstem.
                remaining = updated;
            }
        }

        // Bez błędów składni…
        if (successfulDiagram is not null && parseErrorCount == 0)
        {
            // …sprawdzamy schemat…
            foreach (Issue issue in DiagramValidator.Validate(successfulDiagram).Where(issue => issue.Severity == IssueSeverity.Error))
            {
                // …miejsce problemu…
                (int line, int column) = LocateIssue(source, successfulDiagram, issue);
                // …komunikat…
                string message = issue.Code switch
                {
                    // …brak wejść…
                    "diagram.input.missing" => "Brak deklaracji „wejścia:”. Dodaj np. „wejścia: U”.",
                    // …brak wyjść…
                    "diagram.output.missing" => "Brak deklaracji „wyjścia:”. Dodaj np. „wyjścia: Y”.",
                    // …inne…
                    _ => issue.Message,
                };
                // …dodajemy.
                errors.Add(new BlokScriptDiagnostic(issue.Code, line, column, $"Linia {line}, kolumna {column}: {message}"));
            }
        }

        // Błędy bez powtórzeń, posortowane.
        BlokScriptDiagnostic[] distinct = [.. errors.Distinct().OrderBy(error => error.Line).ThenBy(error => error.Column)];
        // Wynik.
        return new BlokScriptParseResult(distinct.Length == 0 ? successfulDiagram : null, distinct);
    }

    // Czyta cały schemat (pierwszy błąd przerywa).
    private static Diagram ParseCore(string source)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Deklaracje.
        BlokScriptDeclarations declarations = ParseDeclarations(source);
        // Tokeny.
        ImmutableArray<ScriptToken> tokens = BlokScriptTokenizer.Tokenize(source);
        // Szkice elementów.
        List<NodeDraft> nodes = [];
        // Szkice po nazwie.
        Dictionary<string, NodeDraft> nodesByName = new(StringComparer.Ordinal);
        // Połączenia.
        List<ScriptEdge> edges = [];
        // Przypisania wartości.
        List<ValueAssignment> assignments = [];
        // Oczekiwane wyniki.
        List<ExpectedTransfer> expectedTransfers = [];
        // Położenia.
        List<PositionAssignment> positions = [];
        // Nazwy z położeniem.
        HashSet<string> positionedNames = new(StringComparer.Ordinal);
        // Linie tekstu.
        string[] sourceLines = source.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
        // Zadeklarowane nazwy.
        HashSet<string> declaredNames = declarations.Inputs.Concat(declarations.Outputs).Concat(declarations.Sums)
            .Concat(declarations.Branches).Concat(declarations.Blocks).ToHashSet(StringComparer.Ordinal);
        // Bieżąca instrukcja.
        List<ScriptToken> statement = [];

        // Dla każdego tokenu…
        foreach (ScriptToken token in tokens)
        {
            // …koniec instrukcji…
            if (token.Kind is ScriptTokenKind.NewLine or ScriptTokenKind.Semicolon or ScriptTokenKind.End)
            {
                // …czytamy…
                ParseStatement(statement);
                // …nowa…
                statement.Clear();
            }
            // …inaczej…
            else
            {
                // …dodajemy.
                statement.Add(token);
            }
        }

        // Każda zadeklarowana nazwa…
        foreach (string name in declarations.Inputs.Concat(declarations.Outputs).Concat(declarations.Sums)
                     .Concat(declarations.Branches).Concat(declarations.Blocks))
        {
            // …ma szkic.
            _ = GetNamedNode(name);
        }

        // Dla każdego połączenia…
        foreach (ScriptEdge edge in edges)
        {
            // …źródło…
            NodeDraft sourceNode = nodesByName[edge.SourceName];
            // …cel…
            NodeDraft targetNode = nodesByName[edge.TargetName];
            // …z wyjścia…
            if (sourceNode.Kind == ElementKind.Output)
            {
                // …błąd.
                throw Error(edge.SourceToken, $"{edge.SourceName} jest wyjściem, więc nie może wysyłać sygnału dalej.");
            }

            // …do wejścia…
            if (targetNode.Kind == ElementKind.Input)
            {
                // …błąd.
                throw Error(edge.TargetToken, $"Wejście {edge.TargetName} nie może być celem połączenia.");
            }

            // …znak nie przy sumatorze…
            if (edge.Sign is not null && targetNode.Kind != ElementKind.Sum)
            {
                // …błąd.
                throw Error(edge.TargetToken, $"Znak „{edge.Sign}” można podać tylko przy sumatorze, a {edge.TargetName} jest {KindName(targetNode.Kind)}.");
            }

            // …do sumatora…
            if (targetNode.Kind == ElementKind.Sum)
            {
                // …numer wejścia…
                int inputIndex = targetNode.Inputs.Count;
                // …strona…
                Side side = inputIndex switch
                {
                    // …pierwsze z lewej…
                    0 => Side.Left,
                    // …drugie od dołu…
                    1 => Side.Bottom,
                    // …trzecie od góry…
                    2 => Side.Top,
                    // …dalsze z lewej.
                    _ => Side.Left,
                };
                // …dodajemy wejście ze znakiem.
                targetNode.Inputs.Add(new SumInput(edge.Sign is "-" or "−" ? Sign.Minus : Sign.Plus, side));
            }
        }

        // Pierwszy przewód do każdego elementu.
        Dictionary<string, ScriptEdge> firstIncoming = new(StringComparer.Ordinal);
        // Dla każdego połączenia…
        foreach (ScriptEdge edge in edges)
        {
            // …cel…
            NodeDraft destination = nodesByName[edge.TargetName];
            // …sumator…
            if (destination.Kind == ElementKind.Sum)
            {
                // …pomijamy.
                continue;
            }

            // …drugi przewód…
            if (firstIncoming.TryGetValue(edge.TargetName, out ScriptEdge? first))
            {
                // …komunikat…
                string message = destination.Kind == ElementKind.Block
                    ? $"blok {edge.TargetName} ma już sygnał wejściowy (z linii {first.TargetToken.Line}). Rozgałęź sygnał węzłem P albo użyj sumatora."
                    : $"Element {edge.TargetName} ma już podłączone wejście (z linii {first.TargetToken.Line}). Każde wejście może mieć tylko jeden przewód.";
                // …błąd.
                throw Error(edge.TargetToken, message);
            }

            // …zapamiętujemy.
            firstIncoming.Add(edge.TargetName, edge);
        }

        // Schemat z tytułem.
        Diagram diagram = Diagram.Empty.WithTitle(declarations.Title ?? "");
        // Dla każdego szkicu…
        foreach (NodeDraft node in nodes)
        {
            // …element zależny od rodzaju…
            Element element = node.Kind switch
            {
                // …wejście…
                ElementKind.Input => new InputElement("", node.Name, default),
                // …wyjście…
                ElementKind.Output => new OutputElement("", node.Name, default),
                // …sumator…
                ElementKind.Sum => new SumElement("", node.Name, default, [.. node.Inputs], Orientation.Right),
                // …węzeł…
                ElementKind.Branch => new BranchElement("", node.Name, default),
                // …blok…
                ElementKind.Block => new BlockElement("", node.Name, default, node.Value, Orientation.Right),
                // …nieznany: błąd programu.
                _ => throw new InvalidOperationException("Unknown element kind."),
            };
            // …dodajemy…
            diagram = diagram.AddElement(element);
            // …id.
            node.Id = diagram.Elements[^1].Id;
        }

        // Połączenia z rozgałęzieniami.
        List<ScriptEdge> connections = [];
        // Dla każdego szkicu…
        foreach (NodeDraft node in nodes)
        {
            // …przewody z niego…
            List<ScriptEdge> outgoing = edges.Where(edge => edge.SourceName == node.Name).ToList();
            // …węzeł albo mniej niż dwa…
            if (node.Kind == ElementKind.Branch || outgoing.Count < 2)
            {
                // …dalej.
                continue;
            }

            // …nazwa rozgałęzienia…
            string branchName = Naming.NextBranchName(diagram);
            // …położenie…
            GridPoint position = new(checked(diagram.Elements.First(element => element.Id == node.Id).Position.X + 1), 0);
            // …dodajemy…
            diagram = diagram.AddElementAfter(new BranchElement("", branchName, position), node.Id);
            // …id…
            string branchId = diagram.FindByName(branchName)!.Id;
            // …przewód do rozgałęzienia…
            connections.Add(new ScriptEdge(node.Name, branchName, null, outgoing[0].SourceToken, outgoing[0].TargetToken));
            // …dla każdego przewodu…
            foreach (ScriptEdge edge in outgoing)
            {
                // …numer…
                int edgeIndex = edges.IndexOf(edge);
                // …teraz z rozgałęzienia.
                edges[edgeIndex] = edge with { SourceName = branchName };
            }

            // …szkic rozgałęzienia.
            nodesByName.Add(branchName, new NodeDraft(branchName, ElementKind.Branch, null) { Id = branchId });
        }

        // Wszystkie połączenia.
        connections.AddRange(edges);
        // Dla każdego…
        foreach (ScriptEdge edge in connections)
        {
            // …źródło…
            NodeDraft sourceNode = nodesByName[edge.SourceName];
            // …cel…
            NodeDraft targetNode = nodesByName[edge.TargetName];
            // …port (kolejne wejście sumatora)…
            PortRef destination = targetNode.Kind == ElementKind.Sum
                ? PortRef.In(targetNode.Id, targetNode.NextPort++)
                : PortRef.In(targetNode.Id);
            // …łączymy.
            diagram = diagram.Connect(PortRef.Out(sourceNode.Id), destination);
        }

        // Dla każdego położenia…
        foreach (PositionAssignment position in positions)
        {
            // …element…
            Element? element = diagram.FindByName(position.Name);
            // …brak…
            if (element is null)
            {
                // …błąd.
                throw Error(position.NameToken, $"Nie znaleziono elementu „{position.Name}”, którego pozycję podano.");
            }

            // …obrót nie dla bloku ani sumatora…
            if (position.Orientation is not null && element is not (BlockElement or SumElement))
            {
                // …błąd.
                throw Error(position.NameToken, "Orientację można podać tylko dla bloku albo sumatora.");
            }

            // …rozmiar nie dla bloku…
            if (position.Size is not null && element is not BlockElement)
            {
                // …błąd.
                throw Error(position.NameToken, "Rozmiar można podać tylko dla bloku.");
            }

            // …przesuwamy…
            diagram = diagram.MoveElement(element.Id, position.Position);
            // …rozmiar…
            if (position.Size is BlockSize blockSize && diagram.FindByName(position.Name) is BlockElement sizedBlock)
            {
                // …ustawiamy.
                diagram = diagram.ReplaceElement(sizedBlock with { Size = blockSize });
            }

            // …obrót…
            if (position.Orientation is Orientation orientation)
            {
                // …element…
                Element current = diagram.FindByName(position.Name)!;
                // …obrócony…
                Element rotated = current switch
                {
                    // …blok…
                    BlockElement block => block with { Position = position.Position, Orientation = orientation },
                    // …sumator…
                    SumElement sum => sum with { Position = position.Position, Orientation = orientation },
                    // …inny…
                    _ => current,
                };
                // …podmieniamy.
                diagram = diagram.ReplaceElement(rotated);
            }
        }

        // Dla każdego bloku z wartością…
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            // …szkic…
            NodeDraft node = nodesByName[block.Name];
            // …miejsce wartości…
            ScriptToken valueToken = node.ValueToken ?? new ScriptToken(ScriptTokenKind.Name, block.Name, 1, 1);
            // …sprawdzamy wzór.
            ValidateExpression(block.Value!, valueToken);
        }

        // Dla każdego przypisania…
        foreach (ValueAssignment assignment in assignments)
        {
            // …sprawdzamy wzór…
            ValidateExpression(assignment.Expression, assignment.ExpressionToken);
            // …element…
            Element? element = diagram.FindByName(assignment.Name);
            // …blok…
            if (element is BlockElement block)
            {
                // …wartość bloku…
                diagram = diagram.ReplaceElement(block with { Value = assignment.Expression });
            }
            // …brak elementu…
            else if (element is null)
            {
                // …parametr…
                diagram = diagram.WithValue(assignment.Name, assignment.Expression);
            }
            // …inny element…
            else
            {
                // …błąd.
                throw Error(assignment.NameToken, $"Wartość można przypisać do bloku albo parametru, a {assignment.Name} jest {KindName(element)}.");
            }
        }

        // Oczekiwane wyniki.
        List<DiagramExpectation> expectations = [];
        // Nazwy bloków.
        HashSet<string> blockNames = diagram.Elements.OfType<BlockElement>().Select(block => block.Name).ToHashSet(StringComparer.Ordinal);
        // Dla każdego oczekiwania…
        foreach (ExpectedTransfer expected in expectedTransfers)
        {
            // …nie wyjście…
            if (diagram.FindByName(expected.OutputName) is not OutputElement)
            {
                // …błąd…
                throw Error(expected.OutputToken, $"{expected.OutputName} nie jest zadeklarowanym wyjściem.");
            }

            // …nie wejście…
            if (diagram.FindByName(expected.InputName) is not InputElement)
            {
                // …błąd…
                throw Error(expected.InputToken, $"{expected.InputName} nie jest zadeklarowanym wejściem.");
            }

            // …wzór…
            RationalFunction expression = ValidateExpression(expected.Expression, expected.ExpressionToken);
            // …z nazwami bloków: symbolicznie, inaczej liczbowo…
            DiagramExpectationMode mode = expression.Variables.Any(symbol => blockNames.Contains(symbol.Name))
                ? DiagramExpectationMode.Symbolic
                : DiagramExpectationMode.Numeric;
            // …dodajemy.
            expectations.Add(new DiagramExpectation(expected.OutputName, expected.InputName, expected.Expression, mode));
        }

        // Schemat z oczekiwaniami.
        diagram = diagram.WithExpectations(expectations);

        // Schemat.
        return diagram;

        // Funkcja lokalna: czyta jedną instrukcję.
        void ParseStatement(List<ScriptToken> parts)
        {
            // „@” to położenie…
            if (parts.Count > 0 && parts[0].Kind == ScriptTokenKind.At)
            {
                // …czytamy…
                ParsePosition(parts);
                // …koniec.
                return;
            }

            // „oczekiwane”…
            if (parts.Count > 0 && parts[0].Kind == ScriptTokenKind.Keyword && parts[0].CanonicalValue == "expect")
            {
                // …zły zapis…
                if (parts.Count < 5 || parts[1].Kind != ScriptTokenKind.Name || parts[2].Kind != ScriptTokenKind.Slash
                    || parts[3].Kind != ScriptTokenKind.Name || parts[4].Kind != ScriptTokenKind.Equals)
                {
                    // …błąd…
                    throw Error(parts[0], "Oczekiwany zapis wyniku to „oczekiwane Y/U = wyrażenie”.");
                }

                // …wzór do końca…
                string expression = ReadExpression(sourceLines[parts[4].Line - 1], parts[4].Column);
                // …pusty…
                if (expression.Length == 0)
                {
                    // …błąd…
                    throw Error(parts[4], "Po znaku „=” wpisz oczekiwaną transmitancję.");
                }

                // …dodajemy…
                expectedTransfers.Add(new ExpectedTransfer(parts[1].Text, parts[3].Text, expression, parts[1], parts[3], parts[5]));
                // …koniec.
                return;
            }

            // „nazwa = wzór”…
            if (parts.Count >= 2 && parts[0].Kind == ScriptTokenKind.Name && parts[1].Kind == ScriptTokenKind.Equals)
            {
                // …wzór…
                string expression = ReadExpression(sourceLines[parts[1].Line - 1], parts[1].Column);
                // …pusty…
                if (expression.Length == 0)
                {
                    // …błąd…
                    throw Error(parts[1], "Po znaku „=” wpisz wartość bloku albo parametru.");
                }

                // …dodajemy…
                assignments.Add(new ValueAssignment(parts[0].Text, expression, parts[0], parts[2]));
                // …koniec.
                return;
            }

            // Inaczej łańcuch połączeń.
            ParseChain(parts);
        }

        // Funkcja lokalna: czyta położenie „@G1 12,4 odwrócony”.
        void ParsePosition(List<ScriptToken> parts)
        {
            // Brak nazwy…
            if (parts.Count < 2 || parts[1].Kind != ScriptTokenKind.Name)
            {
                // …błąd.
                throw Error(parts[0], "Po znaku „@” wpisz nazwę elementu i jego pozycję, np. „@G1 12,4”.");
            }

            // Nazwa.
            ScriptToken nameToken = parts[1];
            // Pozycja w instrukcji.
            int index = 2;
            // Kolumna.
            int x = ReadCoordinate(parts, ref index, nameToken);
            // Brak przecinka…
            if (index >= parts.Count || parts[index].Kind != ScriptTokenKind.Comma)
            {
                // …błąd.
                throw Error(index < parts.Count ? parts[index] : nameToken, "Współrzędne pozycji rozdziel przecinkiem, np. „@G1 12,4”.");
            }

            // Za przecinek.
            index++;
            // Wiersz.
            int y = ReadCoordinate(parts, ref index, nameToken);
            // Obrót.
            Orientation? orientation = null;
            // Rozmiar.
            BlockSize? size = null;
            // Dalsze słowa…
            while (index < parts.Count)
            {
                // …słowo…
                ScriptToken word = parts[index];
                // …„odwrócony”…
                if (word.Kind == ScriptTokenKind.Keyword && word.CanonicalValue == "flip" && orientation is null)
                {
                    // …w lewo…
                    orientation = Orientation.Left;
                }
                // …słowo obrotu…
                else if (word.Kind == ScriptTokenKind.Name && OrientationWord(word.Text) is Orientation named && orientation is null)
                {
                    // …obrót…
                    orientation = named;
                }
                // …słowo rozmiaru…
                else if (word.Kind == ScriptTokenKind.Name && SizeWord(word.Text) is BlockSize sized && size is null)
                {
                    // …rozmiar…
                    size = sized;
                }
                // …inne…
                else
                {
                    // …błąd…
                    throw Error(word, "Po pozycji można podać orientację („odwrócony”, „góra”, „dół”) i rozmiar bloku („mały”, „duży”), każdą rzecz najwyżej raz.");
                }

                // …dalej.
                index++;
            }

            // Coś zostało…
            if (index != parts.Count)
            {
                // …błąd.
                throw Error(parts[index], "Nieoczekiwany tekst po pozycji elementu.");
            }

            // Drugi raz…
            if (!positionedNames.Add(nameToken.Text))
            {
                // …błąd.
                throw Error(nameToken, $"Pozycję elementu „{nameToken.Text}” można podać tylko raz.");
            }

            // Dodajemy.
            positions.Add(new PositionAssignment(nameToken.Text, new GridPoint(x, y), orientation, size, nameToken));
        }

        // Słowo obrotu.
        static Orientation? OrientationWord(string text) => text.ToLowerInvariant() switch
        {
            // Góra.
            "góra" or "gora" or "up" => Orientation.Up,
            // Dół.
            "dół" or "dol" or "down" => Orientation.Down,
            // Lewo.
            "lewo" or "left" or "odwrócony" or "odwrocony" => Orientation.Left,
            // Prawo.
            "prawo" or "right" => Orientation.Right,
            // Inne.
            _ => null,
        };

        // Słowo rozmiaru.
        static BlockSize? SizeWord(string text) => text.ToLowerInvariant() switch
        {
            // Mały.
            "mały" or "maly" or "small" => BlockSize.Small,
            // Zwykły.
            "normalny" or "normal" => BlockSize.Normal,
            // Duży.
            "duży" or "duzy" or "large" => BlockSize.Large,
            // Inne.
            _ => null,
        };

        // Funkcja lokalna: czyta współrzędną (ze znakiem).
        int ReadCoordinate(List<ScriptToken> parts, ref int index, ScriptToken nameToken)
        {
            // Znak.
            int sign = 1;
            // Plus albo minus…
            if (index < parts.Count && parts[index].Kind is ScriptTokenKind.Minus or ScriptTokenKind.Plus)
            {
                // …znak…
                sign = parts[index].Kind == ScriptTokenKind.Minus ? -1 : 1;
                // …dalej.
                index++;
            }

            // Brak liczby…
            if (index >= parts.Count || parts[index].Kind != ScriptTokenKind.Number)
            {
                // …błąd.
                throw Error(index < parts.Count ? parts[index] : nameToken, "Współrzędne pozycji muszą być liczbami całkowitymi, np. „@G1 12,4”.");
            }

            // Token liczby.
            ScriptToken coordinateToken = parts[index++];
            // Nie liczba całkowita…
            if (!long.TryParse(coordinateToken.Text, NumberStyles.None, CultureInfo.InvariantCulture, out long coordinate))
            {
                // …błąd.
                throw Error(coordinateToken, "Współrzędne pozycji muszą być liczbami całkowitymi mieszczącymi się w dozwolonym zakresie.");
            }

            // Próbujemy…
            try
            {
                // …ze znakiem…
                long signedCoordinate = checked(sign * coordinate);
                // …jako int.
                return checked((int)signedCoordinate);
            }
            // Za duża…
            catch (OverflowException)
            {
                // …błąd.
                throw Error(coordinateToken, "Współrzędna pozycji jest poza dozwolonym zakresem.");
            }
        }

        // Funkcja lokalna: czyta łańcuch „A -> B -> +S”.
        void ParseChain(List<ScriptToken> parts)
        {
            // Bez strzałki…
            if (!parts.Any(part => part.Kind == ScriptTokenKind.Arrow))
            {
                // …nic.
                return;
            }

            // Pozycja.
            int index = 0;
            // Pierwszy element.
            (string sourceName, ScriptToken sourceToken) = ReadNode(parts, ref index);
            // Dopóki są tokeny…
            while (index < parts.Count)
            {
                // …brak strzałki albo elementu…
                if (parts[index++].Kind != ScriptTokenKind.Arrow || index == parts.Count)
                {
                    // …błąd…
                    throw Error(parts[Math.Min(index - 1, parts.Count - 1)], "W łańcuchu połączeń brakuje elementu po strzałce.");
                }

                // …znak…
                string? sign = null;
                // …plus albo minus…
                if (parts[index].Kind is ScriptTokenKind.Plus or ScriptTokenKind.Minus)
                {
                    // …zapamiętujemy…
                    sign = parts[index].Text;
                    // …dalej…
                    index++;
                }

                // …koniec…
                if (index >= parts.Count)
                {
                    // …błąd…
                    throw Error(parts[^1], "Po strzałce wpisz nazwę elementu albo blok w nawiasach kwadratowych.");
                }

                // …token celu…
                ScriptToken targetToken = parts[index];
                // …cel…
                (string targetName, _) = ReadNode(parts, ref index);
                // …połączenie…
                edges.Add(new ScriptEdge(sourceName, targetName, sign, sourceToken, targetToken));
                // …cel staje się źródłem…
                sourceName = targetName;
                // …i jego token.
                sourceToken = targetToken;
            }
        }

        // Funkcja lokalna: czyta element (nazwę albo blok „[wzór]”).
        (string Name, ScriptToken Token) ReadNode(List<ScriptToken> parts, ref int index)
        {
            // Brak…
            if (index >= parts.Count)
            {
                // …błąd.
                throw new FormatException("Brakuje elementu w łańcuchu połączeń.");
            }

            // Token.
            ScriptToken token = parts[index++];
            // Nazwa…
            if (token.Kind == ScriptTokenKind.Name)
            {
                // …zła albo „s”…
                if (!Symbol.TryCreate(token.Text, out _, out string? nameError) || token.Text == "s")
                {
                    // …błąd…
                    throw Error(token, token.Text == "s"
                        ? "Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Wybierz inną nazwę."
                        : nameError!);
                }

                // …szkic…
                _ = GetNamedNode(token.Text);
                // …nazwa.
                return (token.Text, token);
            }

            // Blok w nawiasie…
            if (token.Kind == ScriptTokenKind.BracketExpression)
            {
                // …nazwa automatyczna…
                string name = NextAnonymousName("G", declaredNames.Concat(nodesByName.Keys));
                // …zajęta…
                declaredNames.Add(name);
                // …szkic z wartością…
                NodeDraft block = GetNode(name, ElementKind.Block, token.Text);
                // …miejsce wartości…
                block.ValueToken = token with { Column = token.Column + 1 };
                // …nazwa.
                return (name, token);
            }

            // Inny token: błąd.
            throw Error(token, "Oczekiwano nazwy elementu albo bloku zapisanego w nawiasach kwadratowych.");
        }

        // Funkcja lokalna: szkic dla nazwy (rodzaj z deklaracji).
        NodeDraft GetNamedNode(string name) => GetNode(name, Classify(name, declarations), null);

        // Funkcja lokalna: szkic (istniejący albo nowy).
        NodeDraft GetNode(string name, ElementKind kind, string? value)
        {
            // Istnieje…
            if (nodesByName.TryGetValue(name, out NodeDraft? existing))
            {
                // …sprzeczny…
                if (existing.Kind != kind || (value is not null && existing.Value != value))
                {
                    // …błąd…
                    throw new FormatException($"Element {name} ma sprzeczne deklaracje.");
                }

                // …ten sam.
                return existing;
            }

            // Nowy.
            NodeDraft created = new(name, kind, value);
            // Dodajemy.
            nodes.Add(created);
            // Po nazwie.
            nodesByName.Add(name, created);
            // Szkic.
            return created;
        }
    }

    // Rodzaj elementu z deklaracji albo nazwy.
    private static ElementKind Classify(string name, BlokScriptDeclarations declarations)
    {
        // Wejście.
        if (declarations.Inputs.Contains(name, StringComparer.Ordinal)) return ElementKind.Input;
        // Wyjście.
        if (declarations.Outputs.Contains(name, StringComparer.Ordinal)) return ElementKind.Output;
        // Sumator.
        if (declarations.Sums.Contains(name, StringComparer.Ordinal)) return ElementKind.Sum;
        // Węzeł.
        if (declarations.Branches.Contains(name, StringComparer.Ordinal)) return ElementKind.Branch;
        // Blok.
        if (declarations.Blocks.Contains(name, StringComparer.Ordinal)) return ElementKind.Block;
        // „S” z numerem: sumator.
        if (name.Length > 1 && name[0] == 'S' && name[1..].All(char.IsAsciiDigit)) return ElementKind.Sum;
        // „P” z numerem: węzeł.
        if (name.Length > 1 && name[0] == 'P' && name[1..].All(char.IsAsciiDigit)) return ElementKind.Branch;
        // Inne: blok.
        return ElementKind.Block;
    }

    // Następna wolna nazwa z przedrostkiem.
    private static string NextAnonymousName(string prefix, IEnumerable<string> existingNames)
    {
        // Nazwy.
        string[] names = [.. existingNames];
        // Największy numer.
        int max = 0;
        // Dla każdej…
        foreach (string name in names)
        {
            // …przedrostek i liczba…
            if (name.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(name.AsSpan(prefix.Length), out int number))
            {
                // …większy.
                max = Math.Max(max, number);
            }
        }

        // Kandydat.
        int candidate = checked(max + 1);
        // Zajęty…
        while (names.Contains($"{prefix}{candidate}", StringComparer.Ordinal))
        {
            // …następny.
            candidate = checked(candidate + 1);
        }

        // Nazwa.
        return $"{prefix}{candidate}";
    }

    // "… a G2 jest blokiem." (docs/DSL.md §8): the kind in the instrumental case.
    private static string KindName(ElementKind kind) => kind switch
    {
        // Wejście.
        ElementKind.Input => "wejściem",
        // Wyjście.
        ElementKind.Output => "wyjściem",
        // Sumator.
        ElementKind.Sum => "sumatorem",
        // Węzeł.
        ElementKind.Branch => "węzłem zaczepowym",
        // Blok.
        _ => "blokiem",
    };

    // Rodzaj elementu w narzędniku.
    private static string KindName(Element element) => KindName(element switch
    {
        InputElement => ElementKind.Input,
        OutputElement => ElementKind.Output,
        SumElement => ElementKind.Sum,
        BranchElement => ElementKind.Branch,
        _ => ElementKind.Block,
    });

    // Wyliczenie: rodzaj elementu w szkicu.
    private enum ElementKind { Input, Output, Sum, Branch, Block }

    // Szkic elementu: nazwa, rodzaj, wartość.
    private sealed record NodeDraft(string Name, ElementKind Kind, string? Value)
    {
        // Id w schemacie.
        public string Id { get; set; } = "";
        // Wejścia sumatora.
        public List<SumInput> Inputs { get; } = [];
        // Następny port.
        public int NextPort { get; set; }
        // Miejsce wartości.
        public ScriptToken? ValueToken { get; set; }
    }

    // Połączenie w tekście.
    private sealed record ScriptEdge(string SourceName, string TargetName, string? Sign, ScriptToken SourceToken, ScriptToken TargetToken);

    // Przypisanie wartości.
    private sealed record ValueAssignment(string Name, string Expression, ScriptToken NameToken, ScriptToken ExpressionToken);

    // Oczekiwany wynik.
    private sealed record ExpectedTransfer(string OutputName, string InputName, string Expression, ScriptToken OutputToken, ScriptToken InputToken, ScriptToken ExpressionToken);

    // Położenie elementu.
    private sealed record PositionAssignment(string Name, GridPoint Position, Orientation? Orientation, BlockSize? Size, ScriptToken NameToken);

    // Tytuł z linii (do „;” albo „#”).
    private static string ReadTitle(string line, int colonColumn)
    {
        // Tekst po dwukropku.
        string value = line[Math.Min(colonColumn, line.Length)..];
        // Średnik.
        int semicolon = value.IndexOf(';');
        // Komentarz.
        int comment = value.IndexOf('#');
        // Koniec.
        int end = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(value.Length).Min();
        // Tytuł.
        return value[..end].Trim();
    }

    // Wzór z linii (do „;” albo „#”).
    private static string ReadExpression(string line, int equalsColumn)
    {
        // Tekst po „=”.
        string value = line[Math.Min(equalsColumn, line.Length)..];
        // Średnik.
        int semicolon = value.IndexOf(';');
        // Komentarz.
        int comment = value.IndexOf('#');
        // Koniec.
        int end = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(value.Length).Min();
        // Wzór.
        return value[..end].Trim();
    }

    // Sprawdza wzór i zwraca funkcję wymierną.
    private static RationalFunction ValidateExpression(string expression, ScriptToken startToken)
    {
        // Czytamy.
        ParseResult parsed = ExprParser.Parse(expression);
        // Błąd składni…
        if (!parsed.IsSuccess)
        {
            // …pierwszy…
            ParseError error = parsed.Errors[0];
            // …błąd z miejscem.
            throw Error(startToken with { Column = startToken.Column + error.Position }, error.Message);
        }

        // Próbujemy…
        try
        {
            // …funkcja wymierna.
            return parsed.Value.ToRationalFunction();
        }
        // Dzielenie przez zero…
        catch (DivideByZeroException)
        {
            // …błąd.
            throw Error(startToken, "Wartość zawiera dzielenie przez zero. Zmień mianownik wyrażenia.");
        }
    }

    // Linia i kolumna z komunikatu „Linia N, kolumna M: …”.
    private static (int Line, int Column) ParseLocation(string message)
    {
        // Bez miejsca…
        if (!message.StartsWith("Linia ", StringComparison.Ordinal))
        {
            // …początek.
            return (1, 1);
        }

        // Przecinek.
        int comma = message.IndexOf(", kolumna ", StringComparison.Ordinal);
        // Dwukropek.
        int colon = comma < 0 ? -1 : message.IndexOf(":", comma, StringComparison.Ordinal);
        // Zły zapis…
        if (comma < 0 || colon < 0
            || !int.TryParse(message.AsSpan(6, comma - 6), out int line)
            || !int.TryParse(message.AsSpan(comma + 10, colon - comma - 10), out int column))
        {
            // …początek.
            return (1, 1);
        }

        // Miejsce.
        return (Math.Max(line, 1), Math.Max(column, 1));
    }

    // Komunikat bez „Linia N, kolumna M:”.
    private static string CleanMessage(string message)
    {
        // Dwukropek.
        int colon = message.StartsWith("Linia ", StringComparison.Ordinal) ? message.IndexOf(": ", StringComparison.Ordinal) : -1;
        // Reszta.
        return colon < 0 ? message : message[(colon + 2)..];
    }

    // Zastępuje błędną instrukcję spacjami (żeby czytać dalej).
    private static string RemoveStatement(string source, int line, int column)
    {
        // Początek linii.
        int lineStart = 0;
        // Bieżąca linia.
        int currentLine = 1;
        // Szukamy linii…
        while (lineStart < source.Length && currentLine < line)
        {
            // …koniec linii…
            if (source[lineStart] is '\r' or '\n')
            {
                // …„\r\n”…
                if (source[lineStart] == '\r' && lineStart + 1 < source.Length && source[lineStart + 1] == '\n')
                {
                    // …dwa znaki…
                    lineStart++;
                }

                // …następna linia…
                currentLine++;
            }

            // …dalej.
            lineStart++;
        }

        // Brak linii…
        if (currentLine != line)
        {
            // …bez zmian.
            return source;
        }

        // Koniec linii.
        int lineEnd = lineStart;
        // Szukamy końca…
        while (lineEnd < source.Length && source[lineEnd] is not ('\r' or '\n'))
        {
            // …dalej.
            lineEnd++;
        }

        // Kolumna w linii.
        int relativeColumn = Math.Clamp(column - 1, 0, lineEnd - lineStart);
        // Tekst linii.
        string lineText = source[lineStart..lineEnd];
        // Średnik przed…
        int left = lineText.LastIndexOf(';', Math.Max(0, relativeColumn - 1));
        // …lewy koniec instrukcji.
        left = left < 0 ? 0 : left + 1;
        // Średnik po.
        int semicolon = lineText.IndexOf(';', relativeColumn);
        // Komentarz po.
        int comment = lineText.IndexOf('#', relativeColumn);
        // Prawy koniec.
        int right = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(lineText.Length).Min();
        // Pusty zakres…
        if (right <= left)
        {
            // …cała linia…
            left = 0;
            // …do końca.
            right = lineText.Length;
        }

        // Spacje.
        string replacement = new string(' ', right - left);
        // Tekst ze spacjami.
        return source[..(lineStart + left)] + replacement + source[(lineStart + right)..];
    }

    // Miejsce problemu w tekście (ostatnie wystąpienie nazwy).
    private static (int Line, int Column) LocateIssue(string source, Diagram diagram, Issue issue)
    {
        // Bez elementów…
        if (issue.ElementIds.IsEmpty)
        {
            // …początek.
            return (1, 1);
        }

        // Element.
        Element? element = diagram.Elements.FirstOrDefault(item => item.Id == issue.ElementIds[0]);
        // Brak…
        if (element is null)
        {
            // …początek.
            return (1, 1);
        }

        // Token z nazwą.
        ScriptToken? token = BlokScriptTokenizer.Tokenize(source)
            .LastOrDefault(candidate => candidate.Kind == ScriptTokenKind.Name && candidate.Text == element.Name);
        // Miejsce.
        return token is null ? (1, 1) : (token.Line, token.Column);
    }

    // Błąd z miejscem tokenu.
    private static FormatException Error(ScriptToken token, string message) =>
        new($"Linia {token.Line}, kolumna {token.Column}: {message}");
}
