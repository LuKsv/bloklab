using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Tasks;

public class TaskTypeTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\n\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private sealed class FakeType(string id) : ITaskType
    {
        public string Id => id;

        public string Name => "x";

        public string Description => "x";

        public string IconName => "x";
        public string Example => "";

        public string Route => "/x";

        public TaskResult Solve(string input) => new([]);
    }

    [Fact]
    public void DefaultRegistry_HasTheBlockDiagramFirst_AndFindsItById()
    {
        ITaskType first = TaskTypeRegistry.Default.Types[0];

        Assert.IsType<BlockDiagramTaskType>(first);
        Assert.Same(first, TaskTypeRegistry.Default.Find("schemat"));
        Assert.Null(TaskTypeRegistry.Default.Find("nie-ma"));
        Assert.All(TaskTypeRegistry.Default.Types, type =>
        {
            Assert.False(string.IsNullOrWhiteSpace(type.Name));
            Assert.False(string.IsNullOrWhiteSpace(type.Description));
            Assert.StartsWith("/", type.Route);
        });
    }

    [Fact]
    public void Registry_KeepsTheOrder_AndRejectsRepeatedOrBadIds()
    {
        var registry = new TaskTypeRegistry([new FakeType("b"), new FakeType("a")]);

        Assert.Equal(["b", "a"], registry.Types.Select(type => type.Id));
        Assert.Throws<ArgumentException>(() => new TaskTypeRegistry([new FakeType("a"), new FakeType("a")]));
        Assert.Throws<ArgumentException>(() => new TaskTypeRegistry([new FakeType("Duże")]));
        Assert.Throws<ArgumentException>(() => new TaskTypeRegistry([new FakeType("ze spacją")]));
        Assert.Throws<ArgumentException>(() => new TaskTypeRegistry([new FakeType("")]));
    }

    [Fact]
    public void BlockDiagram_GivesTheMasonAndTheEquationSolution_ForEveryPair()
    {
        TaskResult result = new BlockDiagramTaskType().Solve(Loop);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Solutions.Length);
        Assert.NotEqual(result.Solutions[0].Method, result.Solutions[1].Method);
        Assert.Equal(
            BlokLab.Algebra.Display.TextFormatter.Format(result.Solutions[0].Result),
            BlokLab.Algebra.Display.TextFormatter.Format(result.Solutions[1].Result));
    }

    [Fact]
    public void BlockDiagram_ReportsMistakesInPolish_WithoutThrowing()
    {
        TaskResult result = new BlockDiagramTaskType().Solve("U -> ??? ->");

        Assert.False(result.Succeeded);
        Assert.Empty(result.Solutions);
        Assert.All(result.Errors, message => Assert.StartsWith("Wiersz ", message));
    }

    [Fact]
    public void Failure_NeedsAMessage()
    {
        Assert.Throws<ArgumentException>(() => TaskResult.Failure([]));
    }
}
