using System.Collections.Immutable;
using BlokLab.Algebra;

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

    private static string ReadTitle(string line, int colonColumn)
    {
        string value = line[Math.Min(colonColumn, line.Length)..];
        int semicolon = value.IndexOf(';');
        int comment = value.IndexOf('#');
        int end = new[] { semicolon, comment }.Where(index => index >= 0).DefaultIfEmpty(value.Length).Min();
        return value[..end].Trim();
    }

    private static FormatException Error(ScriptToken token, string message) =>
        new($"Linia {token.Line}, kolumna {token.Column}: {message}");
}
