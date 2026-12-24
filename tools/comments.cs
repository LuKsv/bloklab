#!/usr/bin/env dotnet
#:property PublishAot=false
// BlokLab: narzędzie do komentarzy przy każdej linii kodu (D29, kategoria KOM). Jeden plik C#, uruchamiany bez projektu.
//
// Użycie (z katalogu repozytorium):
//   dotnet run tools/comments.cs -- check <ścieżka…>   linie kodu bez komentarza (pliki .cs albo foldery)
//   dotnet run tools/comments.cs -- same <projekt…>    czy biblioteki z bieżących plików są bajt w bajt takie jak z HEAD
//   dotnet run tools/comments.cs -- selftest           sprawdzenie samego narzędzia na przykładach
//
// Zasady check (docs/DECISIONS.md D29): linia kodu ma komentarz na końcu albo należy do instrukcji, nad którą stoi komentarz.
// Instrukcja na kilka linii (otwarty nawias, linia bez ; { } na końcu) potrzebuje jednego komentarza nad pierwszą linią.
// Bez komentarza mogą być: puste linie, same nawiasy klamrowe ({, }, };, });, …) i dalsze linie grupy `using`.
// Pliki *.Designer.cs sprawdzane łagodniej: komentarz co najwyżej co 15 linii kodu.
// Kod zwrotny: 0 = OK, 1 = braki komentarzy albo różne biblioteki, 2 = zły argument.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

string command = args.Length > 0 ? args[0].ToLowerInvariant() : "";
string[] rest = args.Skip(1).ToArray();
return command switch
{
    "check" => Commands.Check(rest),
    "same" => Commands.Same(rest),
    "selftest" => Commands.SelfTest(),
    _ => Commands.Usage(),
};

static class Commands
{
    public static int Usage()
    {
        Console.Error.WriteLine("Użycie: dotnet run tools/comments.cs -- check <ścieżka…> | same <projekt…> | selftest");
        return 2;
    }

    public static int Check(string[] paths)
    {
        if (paths.Length == 0)
        {
            return Usage();
        }

        var files = new List<string>();
        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                files.Add(Path.GetFullPath(path));
            }
            else if (Directory.Exists(path))
            {
                files.AddRange(Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories)
                    .Where(f => !f.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                    .Select(Path.GetFullPath));
            }
            else
            {
                Console.Error.WriteLine($"Nie ma pliku ani folderu: {path}");
                return 2;
            }
        }

        files = files.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).ToList();
        int missing = 0;
        int code = 0;
        string cwd = Directory.GetCurrentDirectory();
        foreach (string file in files)
        {
            string[] lines = File.ReadAllLines(file);
            CheckResult result = CommentRules.Check(lines, file.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase));
            code += result.CodeLines;
            foreach (int line in result.Missing)
            {
                Console.WriteLine($"{Path.GetRelativePath(cwd, file)}:{line}: {lines[line - 1].Trim()}");
            }

            missing += result.Missing.Count;
        }

        Console.WriteLine($"Plików: {files.Count}, linii kodu: {code}, bez komentarza: {missing}.");
        return missing == 0 ? 0 : 1;
    }

    public static int Same(string[] projects)
    {
        if (projects.Length == 0)
        {
            return Usage();
        }

        string root = Git("rev-parse --show-toplevel").Trim();
        string temp = Path.Combine(Path.GetTempPath(), "bloklab-same-" + Guid.NewGuid().ToString("N")[..8]);
        string head = Path.Combine(temp, "head");
        string work = Path.Combine(temp, "work");
        Directory.CreateDirectory(temp);
        Git($"worktree add --detach \"{head}\" HEAD");
        Git($"worktree add --detach \"{work}\" HEAD");
        try
        {
            // The current files go into the second copy; both copies get LF line ends, because the repository mixes LF and
            // CRLF and a multi-line string would otherwise differ only by its line ends.
            foreach (string changed in ChangedFiles())
            {
                string target = Path.Combine(work, changed);
                if (File.Exists(Path.Combine(root, changed)))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(Path.Combine(root, changed), target, overwrite: true);
                }
                else if (File.Exists(target))
                {
                    File.Delete(target);
                }
            }

            NormalizeLineEnds(head);
            NormalizeLineEnds(work);

            bool allSame = true;
            foreach (string project in projects)
            {
                string file = ProjectFile(Path.GetFullPath(project));
                string relative = Path.GetRelativePath(root, file);
                string name = Path.GetFileNameWithoutExtension(file);
                string now = Path.Combine(temp, name + "-now");
                string before = Path.Combine(temp, name + "-head");
                Build(work, Path.Combine(work, relative), now);
                Build(head, Path.Combine(head, relative), before);
                foreach (string dll in Directory.EnumerateFiles(before, "BlokLab*.dll").Order(StringComparer.Ordinal))
                {
                    string other = Path.Combine(now, Path.GetFileName(dll));
                    bool same = File.Exists(other) && Hash(dll) == Hash(other);
                    allSame &= same;
                    Console.WriteLine($"{Path.GetFileName(dll)}: {(same ? "takie same" : "RÓŻNE")}");
                }
            }

            Console.WriteLine(allSame ? "Wynik: biblioteki takie same jak w HEAD, kod się nie zmienił." : "Wynik: biblioteki różnią się od HEAD, zmienił się kod.");
            return allSame ? 0 : 1;
        }
        finally
        {
            Git($"worktree remove --force \"{head}\"");
            Git($"worktree remove --force \"{work}\"");
            try
            {
                Directory.Delete(temp, recursive: true);
            }
            catch (IOException)
            {
                // A locked file in the temporary folder is left for the system to clean.
            }
        }
    }

    public static int SelfTest()
    {
        var cases = new (string Name, string Code, int[] Missing, bool Designer)[]
        {
            ("bez komentarzy", "using System;\nusing System.Linq;\nnamespace A;\npublic class B\n{\n    public int C() => 1;\n}\n", [1, 3, 4, 6], false),
            ("z komentarzami", "// biblioteki\nusing System;\nusing System.Linq;\n// przestrzeń nazw\nnamespace A;\n// klasa\npublic class B\n{\n    // zwraca 1\n    public int C() => 1;\n}\n", [], false),
            ("komentarz na końcu", "int a = 1; // pierwsza\nint b = 2;\n", [2], false),
            ("instrukcja na kilka linii", "// suma\nint a = Sum(1,\n    2,\n    3);\nint b = list\n    .Where(x => x > 0)\n    .Count();\n", [5], false),
            ("napis z //", "string a = \"http://x\";\n// b\nstring b = @\"c:\\\\d\" + \"//\";\n", [1], false),
            ("napis surowy", "// tekst\nstring a = \"\"\"\n    // to nie komentarz\n    x\n    \"\"\";\nint b = 1;\n", [6], false),
            ("komentarz blokowy", "/* opis */\nint a = 1;\n/*\n x\n*/\nint b = 2;\n", [], false),
            ("atrybut i metoda", "// test\n[Fact]\npublic void T()\n{\n    // nic\n    Run();\n}\n", [], false),
            ("if i else", "// warunek\nif (a)\n{\n    // tak\n    B();\n}\nelse\n{\n    // nie\n    C();\n}\n", [7], false),
            ("interpolacja", "// tekst\nstring a = $\"{b} // {c}\";\nstring d = $\"{(e ? \"x\" : \"y\")}\";\n", [3], false),
            ("komentarz XML nie wystarcza", "/// <summary>Opis.</summary>\npublic int A() => 1;\n// po polsku\n/// <summary>Opis.</summary>\npublic int B() => 2;\n", [2], false),
            ("tablica danych", "// cyfry\nvar d = new Dictionary<char, char>\n{\n    ['0'] = '₀',\n    ['1'] = '₁',\n};\nvar e = 1;\n", [7], false),
            ("operator na początku linii", "// wybór\nvar a = b is { C: 1 }\n    ? 2\n    : 3;\n// tablica\nvar d = new Dictionary<char, string>\n{\n    ['a'] = @\"\\x\",\n    ['b'] = \"y\",\n};\nint e = 1;\n", [11], false),
            ("grupa stałych", "// napisy\npublic const string A = \"a\";\npublic const string B = \"b\";\n\npublic const string C = \"c\";\n", [5], false),
            ("projektant", string.Join("\n", Enumerable.Range(0, 20).Select(i => $"x{i} = 1;")) + "\n", [16], true),
        };

        int failed = 0;
        foreach (var (name, code, expected, designer) in cases)
        {
            CheckResult result = CommentRules.Check(code.Split('\n'), designer);
            bool ok = result.Missing.SequenceEqual(expected);
            failed += ok ? 0 : 1;
            Console.WriteLine($"{(ok ? "OK  " : "BŁĄD")} {name}: braki [{string.Join(", ", result.Missing)}], oczekiwane [{string.Join(", ", expected)}]");
        }

        Console.WriteLine(failed == 0 ? "Wszystkie przykłady zgodne." : $"Niezgodne przykłady: {failed}.");
        return failed == 0 ? 0 : 1;
    }

    private static string ProjectFile(string path)
    {
        if (File.Exists(path) && path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        string[] found = Directory.Exists(path) ? Directory.GetFiles(path, "*.csproj") : [];
        return found.Length == 1 ? found[0] : throw new ArgumentException($"W {path} nie ma dokładnie jednego pliku .csproj.");
    }

    // PathMap hides the folder of the copy: the regex source generator names its types with a hash of the file path.
    private static void Build(string copy, string project, string output)
    {
        string map = Path.TrimEndingDirectorySeparator(Path.GetFullPath(copy)) + Path.DirectorySeparatorChar + "=/_/";
        Run("dotnet", $"build \"{project}\" -c Release -nologo -v q -o \"{output}\" -p:DebugType=none -p:DebugSymbols=false -p:Deterministic=true -p:IncludeSourceRevisionInInformationalVersion=false -p:GenerateDocumentationFile=false \"-p:PathMap={map}\"");
    }

    // Tracked files changed since HEAD and new files that git does not ignore, relative to the repository root.
    private static IEnumerable<string> ChangedFiles()
    {
        string changed = Git("-c core.quotepath=off diff --name-only HEAD") + Git("-c core.quotepath=off ls-files --others --exclude-standard");
        return changed.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal);
    }

    private static void NormalizeLineEnds(string folder)
    {
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file) == ".git")
            {
                continue;
            }

            byte[] bytes = File.ReadAllBytes(file);
            if (Array.IndexOf(bytes, (byte)0) >= 0 || Array.IndexOf(bytes, (byte)'\r') < 0)
            {
                continue;
            }

            var normalized = new List<byte>(bytes.Length);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (!(bytes[i] == '\r' && i + 1 < bytes.Length && bytes[i + 1] == '\n'))
                {
                    normalized.Add(bytes[i]);
                }
            }

            File.WriteAllBytes(file, [.. normalized]);
        }
    }

    private static string Hash(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));

    private static string Git(string arguments) => Run("git", arguments);

    private static string Run(string program, string arguments)
    {
        var info = new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        using Process process = Process.Start(info) ?? throw new InvalidOperationException($"Nie udało się uruchomić {program}.");
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{program} {arguments} zakończył się kodem {process.ExitCode}:\n{output}\n{error.Result}");
        }

        return output;
    }
}

sealed record CheckResult(int CodeLines, List<int> Missing);

static class CommentRules
{
    private const int DesignerGap = 15;

    public static CheckResult Check(IReadOnlyList<string> lines, bool designer)
    {
        List<LineInfo> infos = Lexer.Split(lines);
        var missing = new List<int>();
        int codeLines = 0;
        bool commentAbove = false;
        bool continues = false;
        bool previousUsing = false;
        bool previousData = false;
        bool previousConstant = false;
        bool openerCovered = false;
        int sinceComment = 0;
        for (int i = 0; i < infos.Count; i++)
        {
            LineInfo info = infos[i];
            string code = info.Code.Trim();
            if (code.Length == 0 && info.IsDoc)
            {
                // XML documentation lines are transparent: a Polish comment above them still describes the declaration.
                continue;
            }

            if (code.Length == 0)
            {
                if (info.HasComment)
                {
                    commentAbove = true;
                    sinceComment = 0;
                }
                else if (!info.InsideToken)
                {
                    // An empty line ends what a comment above described, unless the line is inside a multi-line string.
                    commentAbove = commentAbove && continues;
                    // An empty line also ends a group of constants: the next group needs its own comment.
                    previousConstant = false;
                }

                continue;
            }

            if (IsTrivial(code))
            {
                continues = info.OpenDepth > 0;
                commentAbove = commentAbove && continues;
                previousUsing = false;
                // The brace of an initializer (after a commented `… new …` or `… =`) lets the table entries share that comment.
                previousData = code == "{" && openerCovered;
                continue;
            }

            codeLines++;
            bool isUsing = code.StartsWith("using ", StringComparison.Ordinal) && code.EndsWith(';') && !code.Contains('(');
            bool isData = IsData(code);
            bool isConstant = IsConstant(code);
            bool covered = info.HasComment || commentAbove || continues || (isUsing && previousUsing) || (isData && previousData) || (isConstant && previousConstant) || StartsWithOperator(code);
            if (designer)
            {
                sinceComment = info.HasComment ? 0 : sinceComment + 1;
                covered = sinceComment <= DesignerGap;
                if (!covered)
                {
                    sinceComment = 0;
                }
            }

            if (!covered)
            {
                missing.Add(i + 1);
            }

            continues = info.OpenDepth > 0 || !EndsStatement(code);
            commentAbove = continues && (commentAbove || info.HasComment || covered);
            previousUsing = isUsing;
            previousData = isData && covered;
            previousConstant = isConstant && covered;
            openerCovered = covered && (code.Contains("new", StringComparison.Ordinal) || code.EndsWith('='));
        }

        return new CheckResult(codeLines, missing);
    }

    // A data entry of a table: a literal or key = literal, e.g. ['0'] = '₀', or "sin", (strings and chars are empty here).
    // A run of such lines needs one comment above the first.
    private static bool IsData(string code) =>
        System.Text.RegularExpressions.Regex.IsMatch(code, @"^(\[[^\]]*\]\s*=\s*|\w+\s*=\s*)?(''|""""|-?[\w.]+)\s*,?$");

    // A constant of a table of texts, e.g. public const string SplashReady = "Gotowe"; (strings are empty here).
    // A group of such lines without an empty line between them needs one comment above the first.
    private static bool IsConstant(string code) =>
        System.Text.RegularExpressions.Regex.IsMatch(code, @"^((public|internal|private)\s+)?const\s+[\w.?]+\s+\w+\s*=\s*(''|""""|-?[\w.]+)\s*;$");

    // A line that starts with an operator (? : . && || ??) continues the expression of the line above.
    private static bool StartsWithOperator(string code) =>
        code[0] is '?' or ':' or '.' || code.StartsWith("&&", StringComparison.Ordinal) || code.StartsWith("||", StringComparison.Ordinal);

    // Lines with only braces and closing punctuation need no comment of their own.
    private static bool IsTrivial(string code) => code.All(c => c is '{' or '}' or '(' or ')' or '[' or ']' or ';' or ',' or ' ');

    private static bool EndsStatement(string code)
    {
        char last = code[^1];
        return last is ';' or '{' or '}' or ',' || (last == ':' && !code.Contains('?'));
    }
}

sealed record LineInfo(string Code, bool HasComment, int OpenDepth, bool InsideToken, bool IsDoc);

/// <summary>Splits C# text into code and comments line by line, with strings, raw strings, interpolations and block comments.</summary>
static class Lexer
{
    private enum Mode { Code, Block, String, Verbatim, Raw, Char }

    private sealed class Frame
    {
        public Mode Mode;
        public bool Interpolated;
        public int Quotes;
        public int Dollars;
        public int Braces;
    }

    public static List<LineInfo> Split(IReadOnlyList<string> lines)
    {
        var result = new List<LineInfo>();
        var stack = new Stack<Frame>();
        stack.Push(new Frame { Mode = Mode.Code });
        int depth = 0;
        foreach (string raw in lines)
        {
            string line = raw.TrimEnd('\r');
            bool startedInside = stack.Peek().Mode is Mode.Raw or Mode.Verbatim or Mode.Block;
            var code = new StringBuilder();
            bool comment = stack.Peek().Mode == Mode.Block;
            bool doc = false;
            int i = 0;
            while (i < line.Length)
            {
                Frame top = stack.Peek();
                char c = line[i];
                char next = i + 1 < line.Length ? line[i + 1] : '\0';
                switch (top.Mode)
                {
                    case Mode.Block:
                        comment = true;
                        if (c == '*' && next == '/')
                        {
                            stack.Pop();
                            i += 2;
                        }
                        else
                        {
                            i++;
                        }

                        continue;
                    case Mode.Code:
                        if (c == '/' && next == '/')
                        {
                            // An XML comment (///) is English API documentation, not the Polish comment of the line (D29).
                            doc = i + 2 < line.Length && line[i + 2] == '/' && !(i + 3 < line.Length && line[i + 3] == '/');
                            comment = !doc;
                            i = line.Length;
                            continue;
                        }

                        if (c == '/' && next == '*')
                        {
                            comment = true;
                            stack.Push(new Frame { Mode = Mode.Block });
                            i += 2;
                            continue;
                        }

                        if (top.Interpolated && c == '}' && top.Braces == 0)
                        {
                            stack.Pop();
                            i++;
                            continue;
                        }

                        if (top.Interpolated && c == '{')
                        {
                            top.Braces++;
                        }
                        else if (top.Interpolated && c == '}')
                        {
                            top.Braces--;
                        }

                        if (c is '"' or '$' or '@' && TryOpenString(line, ref i, stack))
                        {
                            code.Append('"');
                            continue;
                        }

                        if (c == '\'')
                        {
                            stack.Push(new Frame { Mode = Mode.Char });
                            code.Append('\'');
                            i++;
                            continue;
                        }

                        if (!top.Interpolated)
                        {
                            depth += c is '(' or '[' ? 1 : c is ')' or ']' ? -1 : 0;
                        }

                        code.Append(c);
                        i++;
                        continue;
                    case Mode.Char:
                        if (c == '\\')
                        {
                            i += 2;
                        }
                        else
                        {
                            if (c == '\'')
                            {
                                stack.Pop();
                                code.Append('\'');
                            }

                            i++;
                        }

                        continue;
                    case Mode.String:
                        if (c == '\\')
                        {
                            i += 2;
                            continue;
                        }

                        if (c == '"')
                        {
                            stack.Pop();
                            code.Append('"');
                            i++;
                            continue;
                        }

                        if (top.Interpolated && c == '{')
                        {
                            if (next == '{')
                            {
                                i += 2;
                                continue;
                            }

                            stack.Push(new Frame { Mode = Mode.Code, Interpolated = true });
                        }

                        i++;
                        continue;
                    case Mode.Verbatim:
                        if (c == '"' && next == '"')
                        {
                            i += 2;
                            continue;
                        }

                        if (c == '"')
                        {
                            stack.Pop();
                            code.Append('"');
                            i++;
                            continue;
                        }

                        if (top.Interpolated && c == '{')
                        {
                            if (next == '{')
                            {
                                i += 2;
                                continue;
                            }

                            stack.Push(new Frame { Mode = Mode.Code, Interpolated = true });
                        }

                        i++;
                        continue;
                    case Mode.Raw:
                        if (c == '"' && Count(line, i, '"') >= top.Quotes)
                        {
                            stack.Pop();
                            code.Append('"');
                            i += top.Quotes;
                            continue;
                        }

                        if (top.Dollars > 0 && c == '{' && Count(line, i, '{') >= top.Dollars)
                        {
                            i += top.Dollars;
                            stack.Push(new Frame { Mode = Mode.Code, Interpolated = true });
                            continue;
                        }

                        i++;
                        continue;
                }
            }

            // A regular string or a char literal cannot go past the end of a line.
            while (stack.Peek().Mode is Mode.String or Mode.Char)
            {
                stack.Pop();
            }

            result.Add(new LineInfo(code.ToString(), comment, Math.Max(depth, 0), startedInside, doc && !comment));
        }

        return result;
    }

    // Opens "…", @"…", $"…", $@"…", @$"…", """…""" and $$"""…""" at i; returns false when the characters start no string.
    private static bool TryOpenString(string line, ref int i, Stack<Frame> stack)
    {
        int j = i;
        int dollars = 0;
        bool verbatim = false;
        while (j < line.Length && (line[j] == '$' || line[j] == '@'))
        {
            dollars += line[j] == '$' ? 1 : 0;
            verbatim |= line[j] == '@';
            j++;
        }

        if (j >= line.Length || line[j] != '"')
        {
            return false;
        }

        int quotes = Count(line, j, '"');
        if (quotes >= 3)
        {
            stack.Push(new Frame { Mode = Mode.Raw, Quotes = quotes, Dollars = dollars });
            i = j + quotes;
            return true;
        }

        stack.Push(new Frame { Mode = verbatim ? Mode.Verbatim : Mode.String, Interpolated = dollars > 0 });
        i = j + 1;
        return true;
    }

    private static int Count(string line, int start, char c)
    {
        int n = 0;
        while (start + n < line.Length && line[start + n] == c)
        {
            n++;
        }

        return n;
    }
}
