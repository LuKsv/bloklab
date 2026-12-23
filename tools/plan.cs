#!/usr/bin/env dotnet
#:property PublishAot=false
// BlokLab: narzędzie planu. Jeden plik C#, uruchamiany bez projektu (wymaga .NET 10 SDK).
//
// Użycie (z katalogu repozytorium):
//   dotnet run tools/plan.cs -- next              następny krok do zrobienia
//   dotnet run tools/plan.cs -- next EDI          następny krok z kategorii EDI
//   dotnet run tools/plan.cs -- next EDI-014      konkretny krok (sprawdza zależności)
//   dotnet run tools/plan.cs -- next --n 5        kolejka 5 najbliższych kroków
//   dotnet run tools/plan.cs -- status            postęp kategorii i kamieni milowych
//   dotnet run tools/plan.cs -- check             spójność planu (ID, zależności, cykle)
//   dotnet run tools/plan.cs -- list ALG          kroki jednej kategorii
//   dotnet run tools/plan.cs -- show ALG-012      pełna treść kroku
//
// Format kroku opisuje plan/README.md. Kod zwrotny: 0 = OK, 1 = błędy planu / brak kroku, 2 = zły argument.

using System.Text;
using System.Text.RegularExpressions;

Console.OutputEncoding = Encoding.UTF8;

string? root = FindRoot(Directory.GetCurrentDirectory());
if (root is null)
{
    Console.Error.WriteLine("Nie znaleziono repozytorium BlokLab (szukam folderu 'plan' obok pliku AGENTS.md). Uruchom z katalogu repozytorium.");
    return 2;
}

Plan plan = Plan.Load(Path.Combine(root, "plan"));
string command = args.Length > 0 ? args[0].ToLowerInvariant() : "next";
string[] rest = args.Skip(1).ToArray();

switch (command)
{
    case "next":
        return CmdNext(plan, rest);
    case "status":
        return CmdStatus(plan);
    case "check":
        return CmdCheck(plan);
    case "list":
        return CmdList(plan, rest);
    case "show":
        return CmdShow(plan, rest);
    case "help":
    case "--help":
    case "-h":
        PrintHelp();
        return 0;
    default:
        Console.Error.WriteLine($"Nieznane polecenie: {args[0]}");
        PrintHelp();
        return 2;
}

static void PrintHelp()
{
    Console.WriteLine("Polecenia: next [KAT|ID] [--n N] | status | check | list KAT | show ID");
}

static string? FindRoot(string start)
{
    var dir = new DirectoryInfo(start);
    while (dir is not null)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "plan")) && File.Exists(Path.Combine(dir.FullName, "AGENTS.md")))
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    return null;
}

static int CmdNext(Plan plan, string[] rest)
{
    if (plan.Errors.Count > 0)
    {
        Console.WriteLine("Uwaga: plan ma błędy (uruchom 'check'). Wybór kroku może być niepewny.");
        Console.WriteLine();
    }

    string? filter = null;
    int count = 1;
    for (int i = 0; i < rest.Length; i++)
    {
        if (rest[i] == "--n" && i + 1 < rest.Length && int.TryParse(rest[i + 1], out int n) && n > 0)
        {
            count = n;
            i++;
        }
        else
        {
            filter = rest[i].ToUpperInvariant();
        }
    }

    // Konkretny krok podany po ID.
    if (filter is not null && Plan.IdPattern.IsMatch(filter))
    {
        if (!plan.ById.TryGetValue(filter, out Step? step))
        {
            Console.WriteLine($"Nie ma kroku {filter}.");
            return 1;
        }

        var missing = step.Deps.Where(d => !plan.IsDone(d)).ToList();
        if (step.Status == 'x')
        {
            Console.WriteLine($"Krok {step.Id} jest już zrobiony.");
            return 1;
        }

        if (missing.Count > 0)
        {
            Console.WriteLine($"Krok {step.Id} czeka na: {string.Join(", ", missing)}.");
            Console.WriteLine($"Najpierw zrób: {string.Join(", ", missing.Select(m => Describe(plan, m)))}");
            return 1;
        }

        PrintNext(step);
        return 0;
    }

    if (filter is not null && !plan.Categories.Any(c => c.Code == filter))
    {
        Console.WriteLine($"Nie ma kategorii {filter}. Kategorie: {string.Join(", ", plan.Categories.Select(c => c.Code))}.");
        return 2;
    }

    var inProgress = plan.Steps.Where(s => s.Status == '~' && (filter is null || s.Category.Code == filter)).ToList();
    if (inProgress.Count > 0)
    {
        Console.WriteLine("W trakcie (ktoś już nad tym pracuje):");
        foreach (var s in inProgress)
        {
            Console.WriteLine($"  [~] {s.Id} {s.Title}");
        }

        Console.WriteLine();
    }

    var queue = plan.Queue(filter, count);
    if (queue.Count == 0)
    {
        var open = plan.Steps.Where(s => s.Status != 'x' && (filter is null || s.Category.Code == filter)).ToList();
        if (open.Count == 0)
        {
            Console.WriteLine(filter is null ? "Wszystkie kroki planu są zrobione. Gratulacje!" : $"Kategoria {filter} jest skończona.");
            return 0;
        }

        Console.WriteLine("Brak kroku, który można teraz zacząć.");
        foreach (var s in open.Where(s => s.Status == '!'))
        {
            Console.WriteLine($"  [!] {s.Id} {s.Title} (zablokowany)");
        }

        foreach (var s in open.Where(s => s.Status == ' ').Take(10))
        {
            var waiting = s.Deps.Where(d => !plan.IsDone(d));
            Console.WriteLine($"  [ ] {s.Id} czeka na: {string.Join(", ", waiting)}");
        }

        return 1;
    }

    if (count == 1)
    {
        PrintNext(queue[0]);
    }
    else
    {
        Console.WriteLine($"Kolejka {queue.Count} najbliższych kroków:");
        int i = 1;
        foreach (var s in queue)
        {
            Console.WriteLine($"  {i++,2}. {s.Id} {s.Title} (M{s.Milestone}, {s.Category.FileName})");
        }
    }

    return 0;
}

static void PrintNext(Step step)
{
    Console.WriteLine($"Następny krok: {step.Id} {step.Title}");
    string deps = step.Deps.Count == 0 ? "brak" : string.Join(", ", step.Deps);
    Console.WriteLine($"Kategoria {step.Category.Code} · kamień milowy M{step.Milestone} · zależności: {deps}");
    Console.WriteLine($"Plik: plan/{step.Category.FileName}, linia {step.Line}");
    Console.WriteLine(new string('-', 72));
    Console.WriteLine(step.RawLine);
    foreach (var line in step.Body)
    {
        Console.WriteLine(line);
    }

    Console.WriteLine(new string('-', 72));
    Console.WriteLine($"Po zrobieniu: zmień „- [ ]” na „- [x]” w plan/{step.Category.FileName} (linia {step.Line}),");
    Console.WriteLine($"potem commit: \"{step.Id}: {step.Title}\"");
}

static string Describe(Plan plan, string id) =>
    plan.ById.TryGetValue(id, out var s) ? $"{s.Id} {s.Title}" : id;

static int CmdStatus(Plan plan)
{
    int total = plan.Steps.Count;
    int done = plan.Steps.Count(s => s.Status == 'x');
    Console.WriteLine($"BlokLab: postęp {done}/{total} kroków ({Percent(done, total)}%)");
    Console.WriteLine();
    Console.WriteLine("Kamienie milowe:");
    foreach (var group in plan.Steps.GroupBy(s => s.Milestone).OrderBy(g => g.Key))
    {
        int d = group.Count(s => s.Status == 'x');
        int t = group.Count();
        string mark = d == t ? "gotowe" : "";
        Console.WriteLine($"  M{group.Key,-3} {Bar(d, t)} {d,3}/{t,-3} {mark}");
    }

    Console.WriteLine();
    Console.WriteLine("Kategorie:");
    foreach (var cat in plan.Categories)
    {
        var steps = plan.Steps.Where(s => s.Category == cat).ToList();
        int d = steps.Count(s => s.Status == 'x');
        int blocked = steps.Count(s => s.Status == '!');
        int progress = steps.Count(s => s.Status == '~');
        string extra = (blocked > 0 ? $" zablokowane: {blocked}" : "") + (progress > 0 ? $" w trakcie: {progress}" : "");
        Console.WriteLine($"  {cat.Code,-4} {Bar(d, steps.Count)} {d,3}/{steps.Count,-3} {cat.Title}{extra}");
    }

    var next = plan.Queue(null, 1);
    Console.WriteLine();
    Console.WriteLine(next.Count > 0 ? $"Następny krok: {next[0].Id} {next[0].Title} (napisz GO)" : "Brak kroku do zrobienia teraz.");
    if (plan.Errors.Count > 0)
    {
        Console.WriteLine($"Uwaga: plan ma {plan.Errors.Count} błędów, uruchom 'check'.");
    }

    return 0;
}

static string Bar(int done, int total)
{
    const int Width = 20;
    int filled = total == 0 ? 0 : (int)Math.Round(Width * (double)done / total);
    return "[" + new string('#', filled) + new string('.', Width - filled) + "]";
}

static int Percent(int done, int total) => total == 0 ? 0 : (int)Math.Round(100.0 * done / total);

static int CmdCheck(Plan plan)
{
    var warnings = new List<string>(plan.Warnings);
    var errors = new List<string>(plan.Errors);

    foreach (var step in plan.Steps)
    {
        foreach (var dep in step.Deps)
        {
            if (dep == step.Id)
            {
                errors.Add($"{step.Id}: zależy sam od siebie");
                continue;
            }

            if (!plan.ById.TryGetValue(dep, out var d))
            {
                errors.Add($"{step.Id}: nieznana zależność {dep}");
                continue;
            }

            if (d.Milestone > step.Milestone)
            {
                warnings.Add($"{step.Id} (M{step.Milestone}) zależy od późniejszego {dep} (M{d.Milestone})");
            }

            if (step.Status == 'x' && d.Status != 'x')
            {
                warnings.Add($"{step.Id} jest zrobiony, a jego zależność {dep} nie");
            }
        }
    }

    errors.AddRange(FindCycles(plan));

    foreach (var w in warnings)
    {
        Console.WriteLine($"OSTRZEŻENIE: {w}");
    }

    foreach (var e in errors)
    {
        Console.WriteLine($"BŁĄD: {e}");
    }

    Console.WriteLine($"Plan: {plan.Categories.Count} kategorii, {plan.Steps.Count} kroków, błędy: {errors.Count}, ostrzeżenia: {warnings.Count}.");
    return errors.Count == 0 ? 0 : 1;
}

static List<string> FindCycles(Plan plan)
{
    var result = new List<string>();
    var state = new Dictionary<string, int>(); // 0 = nieodwiedzony, 1 = na stosie, 2 = gotowy
    var stack = new List<string>();

    void Visit(string id)
    {
        state[id] = 1;
        stack.Add(id);
        foreach (var dep in plan.ById[id].Deps)
        {
            if (!plan.ById.ContainsKey(dep))
            {
                continue;
            }

            int s = state.GetValueOrDefault(dep);
            if (s == 1)
            {
                int start = stack.IndexOf(dep);
                result.Add("cykl zależności: " + string.Join(" -> ", stack.Skip(start).Append(dep)));
            }
            else if (s == 0)
            {
                Visit(dep);
            }
        }

        stack.RemoveAt(stack.Count - 1);
        state[id] = 2;
    }

    foreach (var step in plan.Steps)
    {
        if (state.GetValueOrDefault(step.Id) == 0)
        {
            Visit(step.Id);
        }
    }

    return result;
}

static int CmdList(Plan plan, string[] rest)
{
    if (rest.Length == 0)
    {
        Console.WriteLine("Podaj kategorię, np. list ALG. Kategorie: " + string.Join(", ", plan.Categories.Select(c => c.Code)));
        return 2;
    }

    string code = rest[0].ToUpperInvariant();
    var cat = plan.Categories.FirstOrDefault(c => c.Code == code);
    if (cat is null)
    {
        Console.WriteLine($"Nie ma kategorii {code}.");
        return 2;
    }

    Console.WriteLine($"{cat.Code}: {cat.Title} (plan/{cat.FileName})");
    foreach (var s in plan.Steps.Where(s => s.Category == cat))
    {
        Console.WriteLine($"  [{s.Status}] {s.Id} {s.Title} (M{s.Milestone})");
    }

    return 0;
}

static int CmdShow(Plan plan, string[] rest)
{
    if (rest.Length == 0 || !plan.ById.TryGetValue(rest[0].ToUpperInvariant(), out var step))
    {
        Console.WriteLine("Podaj istniejące ID kroku, np. show ALG-012.");
        return 2;
    }

    Console.WriteLine($"plan/{step.Category.FileName}, linia {step.Line}");
    Console.WriteLine(step.RawLine);
    foreach (var line in step.Body)
    {
        Console.WriteLine(line);
    }

    return 0;
}

sealed record Category(string Code, string FileName, string Title, int Order);

sealed class Step
{
    public required string Id { get; init; }
    public required Category Category { get; init; }
    public required char Status { get; init; }
    public required string Title { get; init; }
    public required int Milestone { get; init; }
    public required List<string> Deps { get; init; }
    public required int Line { get; init; }
    public required int Index { get; init; }
    public required string RawLine { get; init; }
    public List<string> Body { get; } = new();
}

sealed class Plan
{
    public static readonly Regex IdPattern = new(@"^[A-Z]{2,4}-\d{3}$", RegexOptions.CultureInvariant);

    static readonly Regex FilePattern = new(@"^(\d{2})-([A-Z]{2,4})\.md$", RegexOptions.CultureInvariant);
    static readonly Regex StepPattern = new(@"^- \[(?<st>[ xX~!])\] \*\*(?<id>[A-Z]{2,4}-\d{3})\*\*\s+(?<rest>.*)$", RegexOptions.CultureInvariant);
    static readonly Regex RestPattern = new(@"^(?<title>.*?)\s+—\s+M(?<m>\d+)\s*(?:—\s*po:\s*(?<deps>.*?))?\s*$", RegexOptions.CultureInvariant);

    public List<Category> Categories { get; } = new();
    public List<Step> Steps { get; } = new();
    public Dictionary<string, Step> ById { get; } = new();
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();

    public bool IsDone(string id) => ById.TryGetValue(id, out var s) && s.Status == 'x';

    public static Plan Load(string planDir)
    {
        var plan = new Plan();
        var files = Directory.GetFiles(planDir, "*.md")
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(f => FilePattern.IsMatch(f))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        int order = 0;
        int index = 0;
        foreach (var file in files)
        {
            var m = FilePattern.Match(file);
            string code = m.Groups[2].Value;
            string[] lines = File.ReadAllLines(Path.Combine(planDir, file), Encoding.UTF8);
            string title = lines.FirstOrDefault(l => l.StartsWith("# ", StringComparison.Ordinal))?[2..].Trim() ?? code;
            var category = new Category(code, file, title, order++);
            plan.Categories.Add(category);

            Step? current = null;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                var sm = StepPattern.Match(line);
                if (sm.Success)
                {
                    current = null;
                    string id = sm.Groups["id"].Value;
                    var rm = RestPattern.Match(sm.Groups["rest"].Value);
                    if (!rm.Success)
                    {
                        plan.Errors.Add($"{file}:{i + 1}: krok {id} nie ma kamienia milowego w formacie „— M3”");
                        continue;
                    }

                    var deps = new List<string>();
                    if (rm.Groups["deps"].Success)
                    {
                        foreach (var raw in rm.Groups["deps"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        {
                            if (IdPattern.IsMatch(raw))
                            {
                                deps.Add(raw);
                            }
                            else
                            {
                                plan.Errors.Add($"{file}:{i + 1}: krok {id} ma niepoprawną zależność „{raw}”");
                            }
                        }
                    }

                    if (!id.StartsWith(code + "-", StringComparison.Ordinal))
                    {
                        plan.Errors.Add($"{file}:{i + 1}: krok {id} leży w pliku kategorii {code}");
                    }

                    char status = sm.Groups["st"].Value[0] == 'X' ? 'x' : sm.Groups["st"].Value[0];
                    var step = new Step
                    {
                        Id = id,
                        Category = category,
                        Status = status,
                        Title = rm.Groups["title"].Value.Trim(),
                        Milestone = int.Parse(rm.Groups["m"].Value, System.Globalization.CultureInfo.InvariantCulture),
                        Deps = deps,
                        Line = i + 1,
                        Index = index++,
                        RawLine = line,
                    };

                    if (!plan.ById.TryAdd(id, step))
                    {
                        plan.Errors.Add($"{file}:{i + 1}: zduplikowane ID {id}");
                        continue;
                    }

                    plan.Steps.Add(step);
                    current = step;
                }
                else if (line.StartsWith("- [", StringComparison.Ordinal))
                {
                    current = null;
                    plan.Errors.Add($"{file}:{i + 1}: wiersz wygląda na krok, ale ma zły format: {line}");
                }
                else if (current is not null && line.Length > 0 && char.IsWhiteSpace(line[0]))
                {
                    current.Body.Add(line);
                }
                else
                {
                    current = null;
                }
            }
        }

        if (plan.Steps.Count == 0)
        {
            plan.Warnings.Add("plan nie zawiera żadnych kroków");
        }

        return plan;
    }

    /// <summary>Zwraca do <paramref name="count"/> kolejnych kroków, symulując wykonywanie ich po kolei.</summary>
    // D17, D23: wersja webowa jest zamrożona (także IO, opisane pod przeglądarkę); jej kategorie nie trafiają do kolejki, chyba że poda się je wprost (np. GO EDI).
    private static readonly HashSet<string> FrozenCategories = new(["WEB", "EDI", "SOL", "DEP", "IO"], StringComparer.Ordinal);

    public List<Step> Queue(string? categoryFilter, int count)
    {
        var frozenIds = new HashSet<string>(Steps.Where(s => FrozenCategories.Contains(s.Category.Code)).Select(s => s.Id), StringComparer.Ordinal);
        var simulatedDone = new HashSet<string>(Steps.Where(s => s.Status == 'x').Select(s => s.Id), StringComparer.Ordinal);
        var result = new List<Step>();
        var ordered = Steps
            .OrderBy(s => s.Category.Code == "KOM" ? 0 : 1) // D29: komentarze do obrony projektu mają pierwszeństwo
            .ThenBy(s => s.Milestone)
            .ThenBy(s => s.Category.Code == "WIN" ? 0 : 1) // D16: wersja Windows Forms jest główna
            .ThenBy(s => s.Category.Order)
            .ThenBy(s => s.Index)
            .ToList();

        while (result.Count < count)
        {
            var next = ordered.FirstOrDefault(s =>
                s.Status == ' '
                && !simulatedDone.Contains(s.Id)
                && (categoryFilter is null ? !FrozenCategories.Contains(s.Category.Code) : s.Category.Code == categoryFilter)
                && s.Deps.All(dep => simulatedDone.Contains(dep) || (categoryFilter is null && frozenIds.Contains(dep))));
            if (next is null)
            {
                break;
            }

            result.Add(next);
            simulatedDone.Add(next.Id);
        }

        return result;
    }
}
