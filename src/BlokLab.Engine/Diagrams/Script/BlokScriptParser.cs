using System.Collections.Immutable;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Parses BlokScript titles and element declarations.</summary>
public static class BlokScriptParser
{
    /// <summary>Reads title and declarations while ignoring other statement kinds handled by later parser stages.</summary>
    /// <exception cref="FormatException">A title or declaration is malformed, repeated, or contains an invalid name.</exception>
    public static BlokScriptDeclarations ParseDeclarations(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ImmutableArray<ScriptToken> tokens = BlokScriptTokenizer.Tokenize(source);
        string[] lines = source.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
        ImmutableArray<string>.Builder inputs = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder outputs = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder sums = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder branches = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<string>.Builder blocks = ImmutableArray.CreateBuilder<string>();
        HashSet<string> declared = new(StringComparer.Ordinal);
        HashSet<string> names = new(StringComparer.Ordinal);
        string? title = null;
        int titleLine = 0;
        List<ScriptToken> statement = [];

        foreach (ScriptToken token in tokens)
        {
            if (token.Kind is ScriptTokenKind.NewLine or ScriptTokenKind.Semicolon or ScriptTokenKind.End)
            {
                ParseStatement(statement);
                statement.Clear();
            }
            else
            {
                statement.Add(token);
            }
        }

        return new BlokScriptDeclarations(title, inputs.ToImmutable(), outputs.ToImmutable(), sums.ToImmutable(), branches.ToImmutable(), blocks.ToImmutable());

        void ParseStatement(List<ScriptToken> parts)
        {
            if (parts.Count == 0 || parts[0].Kind != ScriptTokenKind.Keyword)
            {
                return;
            }

            string? category = parts[0].CanonicalValue switch
            {
                "title" => "title",
                "inputs" => "inputs",
                "outputs" => "outputs",
                "sums" => "sums",
                "branches" => "branches",
                "blocks" => "blocks",
                _ => null,
            };
            if (category is null)
            {
                return;
            }

            ScriptToken keyword = parts[0];
            if (parts.Count < 2 || parts[1].Kind != ScriptTokenKind.Colon)
            {
                throw Error(keyword, $"Po słowie „{keyword.Text}” brakuje dwukropka.");
            }

            if (category == "title")
            {
                if (titleLine != 0)
                {
                    throw Error(keyword, "Tytuł zadania można podać tylko raz.");
                }

                titleLine = keyword.Line;
                title = ReadTitle(lines[keyword.Line - 1], parts[1].Column);
                return;
            }

            if (!declared.Add(category))
            {
                throw Error(keyword, $"Deklarację „{keyword.Text}:” można podać tylko raz.");
            }

            ImmutableArray<string>.Builder destination = category switch
            {
                "inputs" => inputs,
                "outputs" => outputs,
                "sums" => sums,
                "branches" => branches,
                "blocks" => blocks,
                _ => throw new InvalidOperationException("Unknown declaration category."),
            };

            int index = 2;
            if (index == parts.Count)
            {
                throw Error(keyword, $"Po deklaracji „{keyword.Text}:” wpisz co najmniej jedną nazwę.");
            }

            while (index < parts.Count)
            {
                ScriptToken nameToken = parts[index++];
                if (nameToken.Kind != ScriptTokenKind.Name)
                {
                    throw Error(nameToken, "W deklaracji oczekiwano nazwy elementu.");
                }

                if (!Symbol.TryCreate(nameToken.Text, out _, out string? nameError) || nameToken.Text == "s")
                {
                    string message = nameToken.Text == "s"
                        ? "Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Wybierz inną nazwę."
                        : nameError!;
                    throw Error(nameToken, message);
                }

                if (!names.Add(nameToken.Text))
                {
                    throw Error(nameToken, $"Nazwa „{nameToken.Text}” została zadeklarowana więcej niż raz.");
                }

                destination.Add(nameToken.Text);
                if (index < parts.Count)
                {
                    ScriptToken separator = parts[index++];
                    if (separator.Kind != ScriptTokenKind.Comma || index == parts.Count)
                    {
                        throw Error(separator, "Nazwy w deklaracji rozdziel przecinkami.");
                    }
                }
            }
        }
    }

    /// <summary>Parses element chains into a diagram, including sum signs and automatic pickoff nodes.</summary>
    /// <exception cref="FormatException">A chain is malformed or violates the BlokScript element rules.</exception>
    public static Diagram Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        BlokScriptParseResult result = ParseWithDiagnostics(source);
        if (result.Diagram is null)
        {
            throw new FormatException(string.Join(Environment.NewLine, result.Errors.Select(error => error.Message)));
        }

        return result.Diagram;
    }

    /// <summary>Parses and validates the whole file, returning every error with its source location.</summary>
    public static BlokScriptParseResult ParseWithDiagnostics(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        string remaining = source;
        List<BlokScriptDiagnostic> errors = [];
        Diagram? successfulDiagram = null;
        int parseErrorCount = 0;
        int attempts = 0;
        while (attempts++ <= source.Length + 1)
        {
            try
            {
                successfulDiagram = ParseCore(remaining);
                break;
            }
            catch (Exception exception) when (exception is FormatException or DiagramException)
            {
                parseErrorCount++;
                (int line, int column) = ParseLocation(exception.Message);
                string message = CleanMessage(exception.Message);
                errors.Add(new BlokScriptDiagnostic("script.syntax", line, column, $"Linia {line}, kolumna {column}: {message}"));
                string updated = RemoveStatement(remaining, line, column);
                if (updated == remaining)
                {
                    break;
                }

                remaining = updated;
            }
        }

        if (successfulDiagram is not null && parseErrorCount == 0)
        {
            foreach (Issue issue in DiagramValidator.Validate(successfulDiagram).Where(issue => issue.Severity == IssueSeverity.Error))
            {
                (int line, int column) = LocateIssue(source, successfulDiagram, issue);
                string message = issue.Code switch
                {
                    "diagram.input.missing" => "Brak deklaracji „wejścia:”. Dodaj np. „wejścia: U”.",
                    "diagram.output.missing" => "Brak deklaracji „wyjścia:”. Dodaj np. „wyjścia: Y”.",
                    _ => issue.Message,
                };
                errors.Add(new BlokScriptDiagnostic(issue.Code, line, column, $"Linia {line}, kolumna {column}: {message}"));
            }
        }

        BlokScriptDiagnostic[] distinct = [.. errors.Distinct().OrderBy(error => error.Line).ThenBy(error => error.Column)];
        return new BlokScriptParseResult(distinct.Length == 0 ? successfulDiagram : null, distinct);
    }

    private static Diagram ParseCore(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        BlokScriptDeclarations declarations = ParseDeclarations(source);
        ImmutableArray<ScriptToken> tokens = BlokScriptTokenizer.Tokenize(source);
        List<NodeDraft> nodes = [];
        Dictionary<string, NodeDraft> nodesByName = new(StringComparer.Ordinal);
        List<ScriptEdge> edges = [];
        List<ValueAssignment> assignments = [];
        List<ExpectedTransfer> expectedTransfers = [];
        List<PositionAssignment> positions = [];
        HashSet<string> positionedNames = new(StringComparer.Ordinal);
        string[] sourceLines = source.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
        HashSet<string> declaredNames = declarations.Inputs.Concat(declarations.Outputs).Concat(declarations.Sums)
            .Concat(declarations.Branches).Concat(declarations.Blocks).ToHashSet(StringComparer.Ordinal);
        List<ScriptToken> statement = [];

        foreach (ScriptToken token in tokens)
        {
            if (token.Kind is ScriptTokenKind.NewLine or ScriptTokenKind.Semicolon or ScriptTokenKind.End)
            {
                ParseStatement(statement);
                statement.Clear();
            }
            else
            {
                statement.Add(token);
            }
        }

        foreach (string name in declarations.Inputs.Concat(declarations.Outputs).Concat(declarations.Sums)
                     .Concat(declarations.Branches).Concat(declarations.Blocks))
        {
            _ = GetNamedNode(name);
        }

        foreach (ScriptEdge edge in edges)
        {
            NodeDraft sourceNode = nodesByName[edge.SourceName];
            NodeDraft targetNode = nodesByName[edge.TargetName];
            if (sourceNode.Kind == ElementKind.Output)
            {
                throw Error(edge.SourceToken, $"{edge.SourceName} jest wyjściem, więc nie może wysyłać sygnału dalej.");
            }

            if (targetNode.Kind == ElementKind.Input)
            {
                throw Error(edge.TargetToken, $"Wejście {edge.TargetName} nie może być celem połączenia.");
            }

            if (edge.Sign is not null && targetNode.Kind != ElementKind.Sum)
            {
                throw Error(edge.TargetToken, $"Znak „{edge.Sign}” można podać tylko przy sumatorze, a {edge.TargetName} jest {KindName(targetNode.Kind)}.");
            }

            if (targetNode.Kind == ElementKind.Sum)
            {
                int inputIndex = targetNode.Inputs.Count;
                Side side = inputIndex switch
                {
                    0 => Side.Left,
                    1 => Side.Bottom,
                    2 => Side.Top,
                    _ => Side.Left,
                };
                targetNode.Inputs.Add(new SumInput(edge.Sign is "-" or "−" ? Sign.Minus : Sign.Plus, side));
            }
        }

        Dictionary<string, ScriptEdge> firstIncoming = new(StringComparer.Ordinal);
        foreach (ScriptEdge edge in edges)
        {
            NodeDraft destination = nodesByName[edge.TargetName];
            if (destination.Kind == ElementKind.Sum)
            {
                continue;
            }

            if (firstIncoming.TryGetValue(edge.TargetName, out ScriptEdge? first))
            {
                string message = destination.Kind == ElementKind.Block
                    ? $"blok {edge.TargetName} ma już sygnał wejściowy (z linii {first.TargetToken.Line}). Rozgałęź sygnał węzłem P albo użyj sumatora."
                    : $"Element {edge.TargetName} ma już podłączone wejście (z linii {first.TargetToken.Line}). Każde wejście może mieć tylko jeden przewód.";
                throw Error(edge.TargetToken, message);
            }

            firstIncoming.Add(edge.TargetName, edge);
        }

        Diagram diagram = Diagram.Empty.WithTitle(declarations.Title ?? "");
        foreach (NodeDraft node in nodes)
        {
            Element element = node.Kind switch
            {
                ElementKind.Input => new InputElement("", node.Name, default),
                ElementKind.Output => new OutputElement("", node.Name, default),
                ElementKind.Sum => new SumElement("", node.Name, default, [.. node.Inputs], Orientation.Right),
                ElementKind.Branch => new BranchElement("", node.Name, default),
                ElementKind.Block => new BlockElement("", node.Name, default, node.Value, Orientation.Right),
                _ => throw new InvalidOperationException("Unknown element kind."),
            };
            diagram = diagram.AddElement(element);
            node.Id = diagram.Elements[^1].Id;
        }

        List<ScriptEdge> connections = [];
        foreach (NodeDraft node in nodes)
        {
            List<ScriptEdge> outgoing = edges.Where(edge => edge.SourceName == node.Name).ToList();
            if (node.Kind == ElementKind.Branch || outgoing.Count < 2)
            {
                continue;
            }

            string branchName = Naming.NextBranchName(diagram);
            GridPoint position = new(checked(diagram.Elements.First(element => element.Id == node.Id).Position.X + 1), 0);
            diagram = diagram.AddElementAfter(new BranchElement("", branchName, position), node.Id);
            string branchId = diagram.FindByName(branchName)!.Id;
            connections.Add(new ScriptEdge(node.Name, branchName, null, outgoing[0].SourceToken, outgoing[0].TargetToken));
            foreach (ScriptEdge edge in outgoing)
            {
                int edgeIndex = edges.IndexOf(edge);
                edges[edgeIndex] = edge with { SourceName = branchName };
            }

            nodesByName.Add(branchName, new NodeDraft(branchName, ElementKind.Branch, null) { Id = branchId });
        }

        connections.AddRange(edges);
        foreach (ScriptEdge edge in connections)
        {
            NodeDraft sourceNode = nodesByName[edge.SourceName];
            NodeDraft targetNode = nodesByName[edge.TargetName];
            PortRef destination = targetNode.Kind == ElementKind.Sum
                ? PortRef.In(targetNode.Id, targetNode.NextPort++)
                : PortRef.In(targetNode.Id);
            diagram = diagram.Connect(PortRef.Out(sourceNode.Id), destination);
        }

        foreach (PositionAssignment position in positions)
        {
            Element? element = diagram.FindByName(position.Name);
            if (element is null)
            {
                throw Error(position.NameToken, $"Nie znaleziono elementu „{position.Name}”, którego pozycję podano.");
            }

            if (position.Orientation is not null && element is not (BlockElement or SumElement))
            {
                throw Error(position.NameToken, "Orientację można podać tylko dla bloku albo sumatora.");
            }

            if (position.Size is not null && element is not BlockElement)
            {
                throw Error(position.NameToken, "Rozmiar można podać tylko dla bloku.");
            }

            diagram = diagram.MoveElement(element.Id, position.Position);
            if (position.Size is BlockSize blockSize && diagram.FindByName(position.Name) is BlockElement sizedBlock)
            {
                diagram = diagram.ReplaceElement(sizedBlock with { Size = blockSize });
            }

            if (position.Orientation is Orientation orientation)
            {
                Element current = diagram.FindByName(position.Name)!;
                Element rotated = current switch
                {
                    BlockElement block => block with { Position = position.Position, Orientation = orientation },
                    SumElement sum => sum with { Position = position.Position, Orientation = orientation },
                    _ => current,
                };
                diagram = diagram.ReplaceElement(rotated);
            }
        }

        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            NodeDraft node = nodesByName[block.Name];
            ScriptToken valueToken = node.ValueToken ?? new ScriptToken(ScriptTokenKind.Name, block.Name, 1, 1);
            ValidateExpression(block.Value!, valueToken);
        }

        foreach (ValueAssignment assignment in assignments)
        {
            ValidateExpression(assignment.Expression, assignment.ExpressionToken);
            Element? element = diagram.FindByName(assignment.Name);
            if (element is BlockElement block)
            {
                diagram = diagram.ReplaceElement(block with { Value = assignment.Expression });
            }
            else if (element is null)
            {
                diagram = diagram.WithValue(assignment.Name, assignment.Expression);
            }
            else
            {
                throw Error(assignment.NameToken, $"Wartość można przypisać do bloku albo parametru, a {assignment.Name} jest {KindName(element)}.");
            }
        }

        List<DiagramExpectation> expectations = [];
        HashSet<string> blockNames = diagram.Elements.OfType<BlockElement>().Select(block => block.Name).ToHashSet(StringComparer.Ordinal);
        foreach (ExpectedTransfer expected in expectedTransfers)
        {
            if (diagram.FindByName(expected.OutputName) is not OutputElement)
            {
                throw Error(expected.OutputToken, $"{expected.OutputName} nie jest zadeklarowanym wyjściem.");
            }

            if (diagram.FindByName(expected.InputName) is not InputElement)
            {
                throw Error(expected.InputToken, $"{expected.InputName} nie jest zadeklarowanym wejściem.");
            }

            RationalFunction expression = ValidateExpression(expected.Expression, expected.ExpressionToken);
            DiagramExpectationMode mode = expression.Variables.Any(symbol => blockNames.Contains(symbol.Name))
                ? DiagramExpectationMode.Symbolic
                : DiagramExpectationMode.Numeric;
            expectations.Add(new DiagramExpectation(expected.OutputName, expected.InputName, expected.Expression, mode));
        }

        diagram = diagram.WithExpectations(expectations);

        return diagram;

        void ParseStatement(List<ScriptToken> parts)
        {
            if (parts.Count > 0 && parts[0].Kind == ScriptTokenKind.At)
            {
                ParsePosition(parts);
                return;
            }

            if (parts.Count > 0 && parts[0].Kind == ScriptTokenKind.Keyword && parts[0].CanonicalValue == "expect")
            {
                if (parts.Count < 5 || parts[1].Kind != ScriptTokenKind.Name || parts[2].Kind != ScriptTokenKind.Slash
                    || parts[3].Kind != ScriptTokenKind.Name || parts[4].Kind != ScriptTokenKind.Equals)
                {
                    throw Error(parts[0], "Oczekiwany zapis wyniku to „oczekiwane Y/U = wyrażenie”.");
                }

                string expression = ReadExpression(sourceLines[parts[4].Line - 1], parts[4].Column);
                if (expression.Length == 0)
                {
                    throw Error(parts[4], "Po znaku „=” wpisz oczekiwaną transmitancję.");
                }

                expectedTransfers.Add(new ExpectedTransfer(parts[1].Text, parts[3].Text, expression, parts[1], parts[3], parts[5]));
                return;
            }

            if (parts.Count >= 2 && parts[0].Kind == ScriptTokenKind.Name && parts[1].Kind == ScriptTokenKind.Equals)
            {
                string expression = ReadExpression(sourceLines[parts[1].Line - 1], parts[1].Column);
                if (expression.Length == 0)
                {
                    throw Error(parts[1], "Po znaku „=” wpisz wartość bloku albo parametru.");
                }

                assignments.Add(new ValueAssignment(parts[0].Text, expression, parts[0], parts[2]));
                return;
            }

            ParseChain(parts);
        }

        void ParsePosition(List<ScriptToken> parts)
        {
            if (parts.Count < 2 || parts[1].Kind != ScriptTokenKind.Name)
            {
                throw Error(parts[0], "Po znaku „@” wpisz nazwę elementu i jego pozycję, np. „@G1 12,4”.");
            }

            ScriptToken nameToken = parts[1];
            int index = 2;
            int x = ReadCoordinate(parts, ref index, nameToken);
            if (index >= parts.Count || parts[index].Kind != ScriptTokenKind.Comma)
            {
                throw Error(index < parts.Count ? parts[index] : nameToken, "Współrzędne pozycji rozdziel przecinkiem, np. „@G1 12,4”.");
            }

            index++;
            int y = ReadCoordinate(parts, ref index, nameToken);
            Orientation? orientation = null;
            BlockSize? size = null;
            while (index < parts.Count)
            {
                ScriptToken word = parts[index];
                if (word.Kind == ScriptTokenKind.Keyword && word.CanonicalValue == "flip" && orientation is null)
                {
                    orientation = Orientation.Left;
                }
                else if (word.Kind == ScriptTokenKind.Name && OrientationWord(word.Text) is Orientation named && orientation is null)
                {
                    orientation = named;
                }
                else if (word.Kind == ScriptTokenKind.Name && SizeWord(word.Text) is BlockSize sized && size is null)
                {
                    size = sized;
                }
                else
                {
                    throw Error(word, "Po pozycji można podać orientację („odwrócony”, „góra”, „dół”) i rozmiar bloku („mały”, „duży”), każdą rzecz najwyżej raz.");
                }

                index++;
            }

            if (index != parts.Count)
            {
                throw Error(parts[index], "Nieoczekiwany tekst po pozycji elementu.");
            }

            if (!positionedNames.Add(nameToken.Text))
            {
                throw Error(nameToken, $"Pozycję elementu „{nameToken.Text}” można podać tylko raz.");
            }

            positions.Add(new PositionAssignment(nameToken.Text, new GridPoint(x, y), orientation, size, nameToken));
        }

        static Orientation? OrientationWord(string text) => text.ToLowerInvariant() switch
        {
            "góra" or "gora" or "up" => Orientation.Up,
            "dół" or "dol" or "down" => Orientation.Down,
            "lewo" or "left" or "odwrócony" or "odwrocony" => Orientation.Left,
            "prawo" or "right" => Orientation.Right,
            _ => null,
        };

        static BlockSize? SizeWord(string text) => text.ToLowerInvariant() switch
        {
            "mały" or "maly" or "small" => BlockSize.Small,
            "normalny" or "normal" => BlockSize.Normal,
            "duży" or "duzy" or "large" => BlockSize.Large,
            _ => null,
        };

        int ReadCoordinate(List<ScriptToken> parts, ref int index, ScriptToken nameToken)
        {
            int sign = 1;
            if (index < parts.Count && parts[index].Kind is ScriptTokenKind.Minus or ScriptTokenKind.Plus)
            {
                sign = parts[index].Kind == ScriptTokenKind.Minus ? -1 : 1;
                index++;
            }

            if (index >= parts.Count || parts[index].Kind != ScriptTokenKind.Number)
            {
                throw Error(index < parts.Count ? parts[index] : nameToken, "Współrzędne pozycji muszą być liczbami całkowitymi, np. „@G1 12,4”.");
            }

            ScriptToken coordinateToken = parts[index++];
            if (!long.TryParse(coordinateToken.Text, NumberStyles.None, CultureInfo.InvariantCulture, out long coordinate))
            {
                throw Error(coordinateToken, "Współrzędne pozycji muszą być liczbami całkowitymi mieszczącymi się w dozwolonym zakresie.");
            }

            try
            {
                long signedCoordinate = checked(sign * coordinate);
                return checked((int)signedCoordinate);
            }
            catch (OverflowException)
            {
                throw Error(coordinateToken, "Współrzędna pozycji jest poza dozwolonym zakresem.");
            }
        }

        void ParseChain(List<ScriptToken> parts)
        {
            if (!parts.Any(part => part.Kind == ScriptTokenKind.Arrow))
            {
                return;
            }

            int index = 0;
            (string sourceName, ScriptToken sourceToken) = ReadNode(parts, ref index);
            while (index < parts.Count)
            {
                if (parts[index++].Kind != ScriptTokenKind.Arrow || index == parts.Count)
                {
                    throw Error(parts[Math.Min(index - 1, parts.Count - 1)], "W łańcuchu połączeń brakuje elementu po strzałce.");
                }

                string? sign = null;
                if (parts[index].Kind is ScriptTokenKind.Plus or ScriptTokenKind.Minus)
                {
                    sign = parts[index].Text;
                    index++;
                }

                if (index >= parts.Count)
                {
                    throw Error(parts[^1], "Po strzałce wpisz nazwę elementu albo blok w nawiasach kwadratowych.");
                }

                ScriptToken targetToken = parts[index];
                (string targetName, _) = ReadNode(parts, ref index);
                edges.Add(new ScriptEdge(sourceName, targetName, sign, sourceToken, targetToken));
                sourceName = targetName;
                sourceToken = targetToken;
            }
        }

        (string Name, ScriptToken Token) ReadNode(List<ScriptToken> parts, ref int index)
        {
            if (index >= parts.Count)
            {
                throw new FormatException("Brakuje elementu w łańcuchu połączeń.");
            }

            ScriptToken token = parts[index++];
            if (token.Kind == ScriptTokenKind.Name)
            {
                if (!Symbol.TryCreate(token.Text, out _, out string? nameError) || token.Text == "s")
                {
                    throw Error(token, token.Text == "s"
                        ? "Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Wybierz inną nazwę."
                        : nameError!);
                }

                _ = GetNamedNode(token.Text);
                return (token.Text, token);
            }

            if (token.Kind == ScriptTokenKind.BracketExpression)
            {
                string name = NextAnonymousName("G", declaredNames.Concat(nodesByName.Keys));
                declaredNames.Add(name);
                NodeDraft block = GetNode(name, ElementKind.Block, token.Text);
                block.ValueToken = token with { Column = token.Column + 1 };
                return (name, token);
            }

            throw Error(token, "Oczekiwano nazwy elementu albo bloku zapisanego w nawiasach kwadratowych.");
        }

        NodeDraft GetNamedNode(string name) => GetNode(name, Classify(name, declarations), null);

        NodeDraft GetNode(string name, ElementKind kind, string? value)
        {
            if (nodesByName.TryGetValue(name, out NodeDraft? existing))
            {
                if (existing.Kind != kind || (value is not null && existing.Value != value))
                {
                    throw new FormatException($"Element {name} ma sprzeczne deklaracje.");
                }

                return existing;
            }

            NodeDraft created = new(name, kind, value);
            nodes.Add(created);
            nodesByName.Add(name, created);
            return created;
        }
    }

    private static ElementKind Classify(string name, BlokScriptDeclarations declarations)
    {
        if (declarations.Inputs.Contains(name, StringComparer.Ordinal)) return ElementKind.Input;
        if (declarations.Outputs.Contains(name, StringComparer.Ordinal)) return ElementKind.Output;
        if (declarations.Sums.Contains(name, StringComparer.Ordinal)) return ElementKind.Sum;
        if (declarations.Branches.Contains(name, StringComparer.Ordinal)) return ElementKind.Branch;
        if (declarations.Blocks.Contains(name, StringComparer.Ordinal)) return ElementKind.Block;
        if (name.Length > 1 && name[0] == 'S' && name[1..].All(char.IsAsciiDigit)) return ElementKind.Sum;
        if (name.Length > 1 && name[0] == 'P' && name[1..].All(char.IsAsciiDigit)) return ElementKind.Branch;
        return ElementKind.Block;
    }

    private static string NextAnonymousName(string prefix, IEnumerable<string> existingNames)
    {
        string[] names = [.. existingNames];
        int max = 0;
        foreach (string name in names)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(name.AsSpan(prefix.Length), out int number))
            {
                max = Math.Max(max, number);
            }
        }

        int candidate = checked(max + 1);
        while (names.Contains($"{prefix}{candidate}", StringComparer.Ordinal))
        {
            candidate = checked(candidate + 1);
        }

        return $"{prefix}{candidate}";
    }

    // "… a G2 jest blokiem." (docs/DSL.md §8): the kind in the instrumental case.
    private static string KindName(ElementKind kind) => kind switch
    {
        ElementKind.Input => "wejściem",
        ElementKind.Output => "wyjściem",
        ElementKind.Sum => "sumatorem",
        ElementKind.Branch => "węzłem zaczepowym",
        _ => "blokiem",
    };

    private static string KindName(Element element) => KindName(element switch
    {
        InputElement => ElementKind.Input,
        OutputElement => ElementKind.Output,
        SumElement => ElementKind.Sum,
        BranchElement => ElementKind.Branch,
        _ => ElementKind.Block,
    });

    private enum ElementKind { Input, Output, Sum, Branch, Block }

    private sealed record NodeDraft(string Name, ElementKind Kind, string? Value)
    {
        public string Id { get; set; } = "";
        public List<SumInput> Inputs { get; } = [];
        public int NextPort { get; set; }
        public ScriptToken? ValueToken { get; set; }
    }

    private sealed record ScriptEdge(string SourceName, string TargetName, string? Sign, ScriptToken SourceToken, ScriptToken TargetToken);

    private sealed record ValueAssignment(string Name, string Expression, ScriptToken NameToken, ScriptToken ExpressionToken);

    private sealed record ExpectedTransfer(string OutputName, string InputName, string Expression, ScriptToken OutputToken, ScriptToken InputToken, ScriptToken ExpressionToken);

    private sealed record PositionAssignment(string Name, GridPoint Position, Orientation? Orientation, BlockSize? Size, ScriptToken NameToken);

    private static string ReadTitle(string line, int colonColumn)
    {
        string value = line[Math.Min(colonColumn, line.Length)..];
        int semicolon = value.IndexOf(';');
        int comment = value.IndexOf('#');
        int end = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(value.Length).Min();
        return value[..end].Trim();
    }

    private static string ReadExpression(string line, int equalsColumn)
    {
        string value = line[Math.Min(equalsColumn, line.Length)..];
        int semicolon = value.IndexOf(';');
        int comment = value.IndexOf('#');
        int end = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(value.Length).Min();
        return value[..end].Trim();
    }

    private static RationalFunction ValidateExpression(string expression, ScriptToken startToken)
    {
        ParseResult parsed = ExprParser.Parse(expression);
        if (!parsed.IsSuccess)
        {
            ParseError error = parsed.Errors[0];
            throw Error(startToken with { Column = startToken.Column + error.Position }, error.Message);
        }

        try
        {
            return parsed.Value.ToRationalFunction();
        }
        catch (DivideByZeroException)
        {
            throw Error(startToken, "Wartość zawiera dzielenie przez zero. Zmień mianownik wyrażenia.");
        }
    }

    private static (int Line, int Column) ParseLocation(string message)
    {
        if (!message.StartsWith("Linia ", StringComparison.Ordinal))
        {
            return (1, 1);
        }

        int comma = message.IndexOf(", kolumna ", StringComparison.Ordinal);
        int colon = comma < 0 ? -1 : message.IndexOf(":", comma, StringComparison.Ordinal);
        if (comma < 0 || colon < 0
            || !int.TryParse(message.AsSpan(6, comma - 6), out int line)
            || !int.TryParse(message.AsSpan(comma + 10, colon - comma - 10), out int column))
        {
            return (1, 1);
        }

        return (Math.Max(line, 1), Math.Max(column, 1));
    }

    private static string CleanMessage(string message)
    {
        int colon = message.StartsWith("Linia ", StringComparison.Ordinal) ? message.IndexOf(": ", StringComparison.Ordinal) : -1;
        return colon < 0 ? message : message[(colon + 2)..];
    }

    private static string RemoveStatement(string source, int line, int column)
    {
        int lineStart = 0;
        int currentLine = 1;
        while (lineStart < source.Length && currentLine < line)
        {
            if (source[lineStart] is '\r' or '\n')
            {
                if (source[lineStart] == '\r' && lineStart + 1 < source.Length && source[lineStart + 1] == '\n')
                {
                    lineStart++;
                }

                currentLine++;
            }

            lineStart++;
        }

        if (currentLine != line)
        {
            return source;
        }

        int lineEnd = lineStart;
        while (lineEnd < source.Length && source[lineEnd] is not ('\r' or '\n'))
        {
            lineEnd++;
        }

        int relativeColumn = Math.Clamp(column - 1, 0, lineEnd - lineStart);
        string lineText = source[lineStart..lineEnd];
        int left = lineText.LastIndexOf(';', Math.Max(0, relativeColumn - 1));
        left = left < 0 ? 0 : left + 1;
        int semicolon = lineText.IndexOf(';', relativeColumn);
        int comment = lineText.IndexOf('#', relativeColumn);
        int right = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(lineText.Length).Min();
        if (right <= left)
        {
            left = 0;
            right = lineText.Length;
        }

        string replacement = new string(' ', right - left);
        return source[..(lineStart + left)] + replacement + source[(lineStart + right)..];
    }

    private static (int Line, int Column) LocateIssue(string source, Diagram diagram, Issue issue)
    {
        if (issue.ElementIds.IsEmpty)
        {
            return (1, 1);
        }

        Element? element = diagram.Elements.FirstOrDefault(item => item.Id == issue.ElementIds[0]);
        if (element is null)
        {
            return (1, 1);
        }

        ScriptToken? token = BlokScriptTokenizer.Tokenize(source)
            .LastOrDefault(candidate => candidate.Kind == ScriptTokenKind.Name && candidate.Text == element.Name);
        return token is null ? (1, 1) : (token.Line, token.Column);
    }

    private static FormatException Error(ScriptToken token, string message) =>
        new($"Linia {token.Line}, kolumna {token.Column}: {message}");
}
