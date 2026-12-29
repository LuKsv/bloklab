// Biblioteka kolekcji niezmiennych; potem rodzaje zadań, równania i zapis zadań.
using System.Collections.Immutable;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw przykładów.
namespace BlokLab.WinForms.Examples;

/// <summary>
/// The model tasks of the repository (<c>examples/laplace/*.zad</c>, linked into this assembly as resources) for the
/// menu „Przykłady” of the Laplace window (LDZ-016): „Zestaw 1 (z zajęć)” and the groups of the other files.
/// </summary>
// Przykłady Laplace’a wbudowane w program (klasa statyczna).
public static class LaplaceExamples
{
    // Początek nazwy zasobu.
    private const string Prefix = "examples/laplace/";

    // Plik zestawu z zajęć.
    private const string SetFile = "zestaw-1.zad";

    // Liczba zadań na kartce (plik ma je w czterech zapisach).
    private const int SetSize = 6;

    // Rodzaje zadań, które okno rozwiązuje w polu równania (transformata prosta i splot jeszcze nie: LTR-009).
    private static readonly LaplaceTaskKind[] Solvable = [LaplaceTaskKind.Inverse, LaplaceTaskKind.DifferentialEquation, LaplaceTaskKind.EquationSystem];

    /// <summary>The file names of the model files, in name order.</summary>
    // Nazwy plików w kolejności.
    public static ImmutableArray<string> FileNames { get; } = [.. typeof(LaplaceExamples).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(".zad", StringComparison.Ordinal))
        .Select(name => name[Prefix.Length..])
        .Order(StringComparer.Ordinal)];

    /// <summary>The six tasks of the set 1 as on the sheet (the first notation of <c>zestaw-1.zad</c>) with their results.</summary>
    // Zestaw 1 z zajęć: sześć zadań jak na kartce.
    public static ImmutableArray<FileTask> ClassSet => [.. Read(SetFile).Take(SetSize)];

    /// <summary>
    /// The groups of the other files (not the set 1), in the order of <see cref="LaplaceExampleKind"/>; an empty group is left
    /// out, and so are the tasks the window does not solve yet (a forward transform, a convolution).
    /// </summary>
    // Grupy przykładów z pozostałych plików.
    public static ImmutableArray<LaplaceExampleGroup> Groups()
    {
        // Wszystkie zadania poza zestawem z zajęć, każde z rodzajem.
        List<(LaplaceExampleKind Kind, FileTask Task)> tasks = [.. FileNames
            .Where(name => name != SetFile)
            .SelectMany(name => Read(name))
            .Where(task => task.Task.Classification.Kind is { } kind && Solvable.Contains(kind))
            .Select(task => (KindOf(task.Task.Text), task))];
        // Grupy w kolejności rodzajów, bez pustych.
        return [.. Enum.GetValues<LaplaceExampleKind>()
            .Select(kind => new LaplaceExampleGroup(kind, NameOf(kind), [.. tasks.Where(item => item.Kind == kind).Select(item => item.Task)]))
            .Where(group => !group.Tasks.IsEmpty)];
    }

    /// <summary>The Polish name of a group in the menu.</summary>
    // Nazwa grupy po polsku.
    public static string NameOf(LaplaceExampleKind kind) => kind switch
    {
        // Oryginały.
        LaplaceExampleKind.Originals => Ui.LaplaceExampleOriginals,
        // Rząd 1.
        LaplaceExampleKind.FirstOrder => Ui.LaplaceExampleFirstOrder,
        // Rząd 2 i wyższe.
        LaplaceExampleKind.SecondOrder => Ui.LaplaceExampleSecondOrder,
        // Układy.
        LaplaceExampleKind.Systems => Ui.LaplaceExampleSystems,
        // Opóźnienia.
        _ => Ui.LaplaceExampleDelays,
    };

    /// <summary>The group of one task: an equation by its order, a system, an original with or without a delay.</summary>
    // Rodzaj zadania (jak rozpoznaje je rozwiązywanie zestawu).
    public static LaplaceExampleKind KindOf(string task)
    {
        // Jedno równanie…
        if (OdeParser.TryParse(task, out OdeTask? ode, out _))
        {
            // …według rzędu.
            return ode.Equation.Order == 1 ? LaplaceExampleKind.FirstOrder : LaplaceExampleKind.SecondOrder;
        }

        // Funkcja F(s)…
        if (TaskSFunctionParser.TryParse(task, out SFunctionTask? original, out _))
        {
            // …z opóźnieniem albo bez.
            return original.Delay.IsZero ? LaplaceExampleKind.Originals : LaplaceExampleKind.Delays;
        }

        // Inaczej układ.
        return LaplaceExampleKind.Systems;
    }

    // Zadania jednego pliku.
    private static ImmutableArray<FileTask> Read(string fileName)
    {
        // Strumień zasobu (albo błąd).
        using Stream stream = typeof(LaplaceExamples).Assembly.GetManifestResourceStream(Prefix + fileName)
            ?? throw new ArgumentException($"There is no example {fileName}.", nameof(fileName));
        // Czytnik.
        using var reader = new StreamReader(stream);
        // Plik wzorcowy musi się dać przeczytać (sprawdza to test zbiorczy).
        return TaskFileFormat.TryRead(reader.ReadToEnd(), out TaskFile? file, out _)
            // Zadania.
            ? file.Tasks
            // Błąd w pliku wbudowanym.
            : throw new InvalidOperationException($"The example {fileName} cannot be read.");
    }
}
