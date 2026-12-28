using BlokLab.Engine.Photo;

namespace BlokLab.Engine.Tests.Photo;

/// <summary>Reading a page of tasks from a photo (LDZ-025) with a fake recognizer: the tasks, the correction, the failure.</summary>
public sealed class TaskPhotoReadingTests
{
    private const string Six = """
        Znaleźć oryginał:
        1. F(s) = 2/(s^2(3s+1))
        2. Y(s) = 2/((s+2)(s-3)^2)
        Rozwiązać równania różniczkowe:
        3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2
        4. 3x' + e^(-t) + x = 4, x(0+) = 1
        5. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        6. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
        # niepewne: 4: nieczytelny współczynnik przy x', przyjęto 3
        """;

    private sealed class Fake(params string[] answers) : IDiagramRecognizer
    {
        public List<RecognitionRequest> Requests { get; } = [];

        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
        {
            Requests.Add(request);
            return Task.FromResult(answers[Math.Min(Requests.Count - 1, answers.Length - 1)]);
        }
    }

    private static readonly byte[] Image = [1, 2, 3];

    [Fact]
    public async Task SixTasks_AreRead_WithTheUncertainOne()
    {
        var fake = new Fake(Six);

        var read = Assert.IsType<RecognizedTasks>(await TaskPhotoReading.Instance.ReadAsync(fake, Image, "image/jpeg", TestContext.Current.CancellationToken));

        Assert.Equal(TaskPrompt.Text, Assert.Single(fake.Requests).Prompt);
        Assert.Equal([1, 2, 3, 4, 5, 6], read.Tasks.Select(task => task.Number));
        Assert.Equal("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", read.Tasks[4].Text);
        Assert.Equal([4], read.UncertainTasks);
        Assert.False(read.WasCorrected);
    }

    [Fact]
    public async Task AnUnreadableTask_AsksForACorrection_WithTheProblem()
    {
        var fake = new Fake("1. x' + = 2\n2. F(s) = 1/(s+1)", "1. x' + x = 2, x(0+) = 0\n2. F(s) = 1/(s+1)");

        var read = Assert.IsType<RecognizedTasks>(await TaskPhotoReading.Instance.ReadAsync(fake, Image, "image/png", TestContext.Current.CancellationToken));

        Assert.Equal(2, fake.Requests.Count);
        Assert.Contains(fake.Requests[1].ProblemList, problem => problem.StartsWith("zadanie 1:", StringComparison.Ordinal));
        Assert.True(read.WasCorrected);
        Assert.Equal("x' + x = 2, x(0+) = 0", read.Tasks[0].Text);
    }

    [Fact]
    public async Task NoTasks_GiveAPolishMessage()
    {
        var fake = new Fake("To jest zdjęcie kota.");

        var error = await Assert.ThrowsAsync<RecognitionException>(() => TaskPhotoReading.Instance.ReadAsync(fake, Image, "image/jpeg", TestContext.Current.CancellationToken));

        Assert.StartsWith("Nie udało się odczytać zadań ze zdjęcia:", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePrompt_HasTheNotationAndTheExamples()
    {
        Assert.Contains("zapisie BlokLab", TaskPrompt.Text, StringComparison.Ordinal);
        Assert.Contains(DiagramPrompt.UncertainMarker, TaskPrompt.Text, StringComparison.Ordinal);
        Assert.Equal(2, TaskPrompt.Examples.Length);
    }
}
