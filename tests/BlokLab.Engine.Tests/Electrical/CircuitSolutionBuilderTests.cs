using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Electrical;

public sealed class CircuitSolutionBuilderTests
{
    private static readonly ElectricalCircuitTaskType Type = new();

    private static Solution Solve(string script)
    {
        TaskResult result = Type.Solve(script);
        Assert.True(result.Succeeded, string.Join("\n", result.Errors));
        return Assert.Single(result.Solutions);
    }

    private static string[] Parts(Solution solution) =>
        [.. solution.Steps.Where(step => step.Kind is StepKind.Step or StepKind.Check).Select(step => step.Title[..step.Title.IndexOf(':', StringComparison.Ordinal)]).Distinct()];

    private static void AssertBlocks(Solution solution)
    {
        Assert.Equal(StepKind.Theory, solution.Steps[0].Kind);
        Assert.Equal(StepKind.Data, solution.Steps[1].Kind);
        Assert.Equal(StepKind.Result, solution.Steps[^1].Kind);
        Assert.Equal(Enumerable.Range(1, solution.Steps.Length), solution.Steps.Select(step => step.Number));
        Assert.Empty(solution.Warnings);
        Assert.All(solution.Steps.Where(step => step.Kind == StepKind.Check), step => Assert.DoesNotContain("błąd programu", step.Verdict ?? string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void Task2_HasTheEquationAndTheResponse()
    {
        Solution solution = Solve(CircuitScriptTests.Task2);

        AssertBlocks(solution);
        Assert.Equal(["Równanie", "Odpowiedź"], Parts(solution));
        string result = string.Join(" | ", solution.Steps[^1].Formulas.Select(UnicodeFormatter.Format));
        Assert.Contains("u_C", result, StringComparison.Ordinal);
        Assert.Contains("u_R(t)", result, StringComparison.Ordinal);
        Assert.Contains("Odpowiedź obwodu na wymuszenie", solution.Steps[0].Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Task3_HasTheDefaultParts()
    {
        Solution solution = Solve(CircuitScriptTests.Task3);

        AssertBlocks(solution);
        Assert.Equal(["Równanie", "Transmitancja", "Odpowiedź"], Parts(solution));
        Assert.Contains("podstawienie do równania", solution.VerifiedBy);
        Assert.Contains("metoda potencjałów węzłowych", solution.VerifiedBy);
    }

    [Fact]
    public void Task4_HasTheVoltageOfTheInductor()
    {
        Solution solution = Solve(CircuitScriptTests.Task4);

        AssertBlocks(solution);
        Assert.Equal(["Równanie", "Transmitancja", "Odpowiedź"], Parts(solution));
        Assert.Contains(solution.Steps[^1].Formulas, formula => UnicodeFormatter.Format(formula).StartsWith("u_L(t) = 5e", StringComparison.Ordinal));
    }

    [Fact]
    public void Task5_HasTheTransferAndTheStateEquations()
    {
        Solution solution = Solve(CircuitScriptTests.Task5);

        AssertBlocks(solution);
        Assert.Equal(["Transmitancja", "Równania stanu"], Parts(solution));
        Assert.Contains("transmitancja obwodu: C(sI − A)⁻¹B + D", solution.VerifiedBy);
        Assert.Contains("Równania stanu obwodu", solution.Steps[0].Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheType_IsRegistered_AndItsExampleIsSolved()
    {
        Assert.Same(typeof(ElectricalCircuitTaskType), TaskTypeRegistry.Default.Find("elektryczne")?.GetType());
        Assert.True(Type.Solve(Type.Example).Succeeded);
    }

    [Fact]
    public void Mistakes_AreReportedWithTheLine()
    {
        TaskResult result = Type.Solve("e 1 0\nX 1 2\n");

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.StartsWith("Linia 2:", StringComparison.Ordinal));
        Assert.False(Type.Solve("   ").Succeeded);
    }

    [Fact]
    public void TheData_HaveNoTextOfTheCircuit_OnlyTheInputTheOutputAndTheQuestions()
    {
        Solution solution = Solve("e 1 0\nR 1 2\nC 2 0\nwyjście: uC");
        string data = solution.Steps[1].Body.ToPlainText();

        Assert.DoesNotContain("Obwód:", data, StringComparison.Ordinal);
        Assert.DoesNotContain("węzły", data, StringComparison.Ordinal);
        Assert.Contains("Wejście: e(t)", data, StringComparison.Ordinal);
        Assert.Contains("Szukamy:", data, StringComparison.Ordinal);
    }
}
