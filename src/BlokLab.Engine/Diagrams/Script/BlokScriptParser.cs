using System.Collections.Immutable;
using BlokLab.Algebra;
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
        BlokScriptDeclarations declarations = ParseDeclarations(source);
        ImmutableArray<ScriptToken> tokens = BlokScriptTokenizer.Tokenize(source);
        List<NodeDraft> nodes = [];
        Dictionary<string, NodeDraft> nodesByName = new(StringComparer.Ordinal);
        List<ScriptEdge> edges = [];
        List<ValueAssignment> assignments = [];
        List<ExpectedTransfer> expectedTransfers = [];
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
                throw Error(edge.TargetToken, $"Znak „{edge.Sign}” można podać tylko przy sumatorze, a {edge.TargetName} jest innym elementem.");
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
                targetNode.Inputs.Add(new SumInput(edge.Sign == "-" ? Sign.Minus : Sign.Plus, side));
            }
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

        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            _ = BlockValues.Parse(block.Value!);
        }

        foreach (ValueAssignment assignment in assignments)
        {
            _ = BlockValues.Parse(assignment.Expression);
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
                throw Error(assignment.NameToken, $"Wartość można przypisać do bloku albo parametru, a {assignment.Name} jest innym elementem.");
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

            RationalFunction expression = BlockValues.Parse(expected.Expression);
            DiagramExpectationMode mode = expression.Variables.Any(symbol => blockNames.Contains(symbol.Name))
                ? DiagramExpectationMode.Symbolic
                : DiagramExpectationMode.Numeric;
            expectations.Add(new DiagramExpectation(expected.OutputName, expected.InputName, expected.Expression, mode));
        }

        diagram = diagram.WithExpectations(expectations);

        return diagram;

        void ParseStatement(List<ScriptToken> parts)
        {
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

                expectedTransfers.Add(new ExpectedTransfer(parts[1].Text, parts[3].Text, expression, parts[1], parts[3]));
                return;
            }

            if (parts.Count >= 2 && parts[0].Kind == ScriptTokenKind.Name && parts[1].Kind == ScriptTokenKind.Equals)
            {
                string expression = ReadExpression(sourceLines[parts[1].Line - 1], parts[1].Column);
                if (expression.Length == 0)
                {
                    throw Error(parts[1], "Po znaku „=” wpisz wartość bloku albo parametru.");
                }

                assignments.Add(new ValueAssignment(parts[0].Text, expression, parts[0]));
                return;
            }

            ParseChain(parts);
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
                    sign = parts[index].Kind == ScriptTokenKind.Minus ? "-" : "+";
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
                _ = GetNamedNode(token.Text);
                return (token.Text, token);
            }

            if (token.Kind == ScriptTokenKind.BracketExpression)
            {
                string name = NextAnonymousName("G", declaredNames.Concat(nodesByName.Keys));
                declaredNames.Add(name);
                _ = GetNode(name, ElementKind.Block, token.Text);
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

    private enum ElementKind { Input, Output, Sum, Branch, Block }

    private sealed record NodeDraft(string Name, ElementKind Kind, string? Value)
    {
        public string Id { get; set; } = "";
        public List<SumInput> Inputs { get; } = [];
        public int NextPort { get; set; }
    }

    private sealed record ScriptEdge(string SourceName, string TargetName, string? Sign, ScriptToken SourceToken, ScriptToken TargetToken);

    private sealed record ValueAssignment(string Name, string Expression, ScriptToken NameToken);

    private sealed record ExpectedTransfer(string OutputName, string InputName, string Expression, ScriptToken OutputToken, ScriptToken InputToken);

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

    private static FormatException Error(ScriptToken token, string message) =>
        new($"Linia {token.Line}, kolumna {token.Column}: {message}");
}
