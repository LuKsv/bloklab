using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The <c>.zad</c> file (LWE-013): reading, writing back, versions and wrong files with Polish messages.</summary>
public sealed class TaskFileFormatTests
{
    private const string Sample = """
        # BlokLab zadania 1
        tytuł: Zestaw 1
        postać: sin-cos
        # uwaga: zadania z zajęć
        Znaleźć oryginał:
        1. F(s) = 2/(s^2(3s+1))
        oczekiwane: f(t) = 2t - 6 + 6e^(-t/3)
        Rozwiązać równania:
        2. x' = -x + y
        y' = -y, x(0) = 1, y(0) = 0
        3. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        oczekiwane v(t) = 2e^(-2t)(1 + 4t)
        oczekiwane: v(0) = 2
        """;

    private static TaskFile Read(string text)
    {
        Assert.True(TaskFileFormat.TryRead(text, out TaskFile? file, out ParseError? error), error?.Message);
        return file;
    }

    private static ParseError Error(string text)
    {
        Assert.False(TaskFileFormat.TryRead(text, out _, out ParseError? error));
        Assert.DoesNotContain("exception", error.Message, StringComparison.OrdinalIgnoreCase);
        return error;
    }

    [Fact]
    public void AFile_IsRead_WithTitleSettingsTasksAndResults()
    {
        TaskFile file = Read(Sample);

        Assert.Equal("Zestaw 1", file.Title);
        Assert.Equal("sin-cos", file.Settings["postać"]);
        Assert.Equal(TaskFileFormat.Version, file.SourceVersion);
        Assert.Equal([1, 2, 3], file.Tasks.Select(task => task.Task.Number));
        Assert.Equal(["f(t) = 2t - 6 + 6e^(-t/3)"], file.Tasks[0].Expected);
        Assert.Empty(file.Tasks[1].Expected);
        Assert.Equal(["v(t) = 2e^(-2t)(1 + 4t)", "v(0) = 2"], file.Tasks[2].Expected);
        Assert.Equal(
            [LaplaceTaskKind.Inverse, LaplaceTaskKind.EquationSystem, LaplaceTaskKind.DifferentialEquation],
            file.Tasks.Select(task => task.Task.Classification.Kind!.Value));
    }

    [Fact]
    public void TheRangeOfATask_PointsAtTheOriginalText()
    {
        FileTask task = Read(Sample).Tasks[0];

        Assert.Equal("F(s) = 2/(s^2(3s+1))", Sample.Substring(task.Task.Start, task.Task.Length));
    }

    [Theory]
    [InlineData(Sample)]
    [InlineData("1. F(s) = 1/(s+1)\n2. f(t) = 3te^(-2t)")]
    [InlineData("# BlokLab zadania 1\nZnaleźć transformatę:\n1) 5\nZnaleźć oryginał:\n2) 5\noczekiwane: f(t) = 5δ(t)")]
    public void WriteThenRead_GivesTheSameSet(string text)
    {
        TaskFile file = Read(text);

        TaskFile again = Read(TaskFileFormat.Write(file));

        Assert.Equal(file.Title, again.Title);
        Assert.Equal(file.Settings, again.Settings);
        Assert.Equal(
            file.Tasks.Select(task => (task.Task.Number, task.Task.Text, task.Task.Heading, task.Task.Classification.Kind, string.Join("|", task.Expected))),
            again.Tasks.Select(task => (task.Task.Number, task.Task.Text, task.Task.Heading, task.Task.Classification.Kind, string.Join("|", task.Expected))));
        Assert.StartsWith("# BlokLab zadania 1\r\n", TaskFileFormat.Write(file), StringComparison.Ordinal);
    }

    [Fact]
    public void AFileWithoutTheFirstLine_IsVersion0_AndIsMigrated()
    {
        TaskFile file = Read("Znaleźć oryginał:\n1. F(s) = 1/s");

        Assert.Equal(0, file.SourceVersion);
        Assert.StartsWith("# BlokLab zadania 1", TaskFileFormat.Write(file), StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstLineWithoutANumber_IsVersion1() =>
        Assert.Equal(1, Read("# BlokLab zadania\n1. F(s) = 1/s").SourceVersion);

    [Fact]
    public void ANewerVersion_IsRefused_WithAPolishMessage()
    {
        ParseError error = Error("# BlokLab zadania 7\n1. F(s) = 1/s");

        Assert.Contains("nowsza wersja programu (format 7)", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, error.Position);
    }

    [Fact]
    public void AWrongVersionNumber_IsRefused() =>
        Assert.Contains("numeru wersji „x”", Error("# BlokLab zadania x\n1. F(s) = 1/s").Message, StringComparison.Ordinal);

    [Fact]
    public void AFileWithoutTasks_IsRefused() =>
        Assert.Contains("nie ma żadnego zadania", Error("# BlokLab zadania 1\ntytuł: pusty").Message, StringComparison.Ordinal);

    [Fact]
    public void AnUnknownForm_IsRefused_AtItsPlace()
    {
        const string Text = "# BlokLab zadania 1\npostać: amplituda-faza\n1. F(s) = 1/s";
        ParseError error = Error(Text);

        Assert.Contains("Nieznana postać wyniku „amplituda-faza”", error.Message, StringComparison.Ordinal);
        Assert.Equal(Text.IndexOf("amplituda", StringComparison.Ordinal), error.Position);
    }

    [Fact]
    public void AResultBeforeTheFirstTask_IsRefused() =>
        Assert.Contains("przed pierwszym zadaniem", Error("oczekiwane: f(t) = 1\n1. F(s) = 1/s").Message, StringComparison.Ordinal);

    [Fact]
    public void TheExampleSet_IsAValidFile()
    {
        TaskFile file = Read(File.ReadAllText(RepositoryFiles.PathOf("examples/laplace/zestaw-1.zad")));

        Assert.Equal(24, file.Tasks.Length);
        Assert.Equal(1, file.SourceVersion);
    }
}
