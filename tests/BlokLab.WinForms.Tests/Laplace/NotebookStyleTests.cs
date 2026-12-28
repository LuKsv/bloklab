using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The notebook of set 1 (LDZ-032) in the order and with the content of docs/STYL.md: the task as a formula and „… = ?”,
/// the announcements of the method as plain text, the lines of the calculation, the crossed out factors, the result in a
/// frame with the values of STYL §4, „Uwagi” and „Sprawdzenie” with „zgodne z warunkiem początkowym”.
/// </summary>
public sealed class NotebookStyleTests
{
    private const string Set1 = """
        1. F(s) = 2/(s^2(3s+1))
        2. Y(s) = 2/((s+2)(s-3)^2)
        3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2
        4. 3x' + e^(-t) + x = 4, x(0+) = 1
        5. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        6. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
        """;

    private static readonly Lazy<IReadOnlyList<SolvedSetTask>> Tasks = new(() => SetTaskSolver.SolveAll(TaskSetParser.Split(Set1)));

    private static List<string> Texts(int number) =>
    [
        .. NotebookBlock.Of(Tasks.Value[number - 1].Solution!, number).Select(block => block switch
        {
            NotebookBlock.Heading heading => "# " + heading.Text,
            NotebookBlock.Line line => line.Content.ToPlainText(),
            NotebookBlock.Remark remark => remark.Text,
            NotebookBlock.Verdict verdict => "→ " + verdict.Text,
            NotebookBlock.Formula formula => "= " + UnicodeFormatter.Format(formula.Node),
            _ => "?",
        }),
    ];

    private static void InOrder(List<string> texts, params string[] fragments)
    {
        int at = 0;
        foreach (string fragment in fragments)
        {
            int found = texts.FindIndex(at, text => text.Contains(fragment, StringComparison.Ordinal));
            Assert.True(found >= 0, $"„{fragment}” not found after line {at} in:\n{string.Join('\n', texts)}");
            at = found + 1;
        }
    }

    [Theory]
    [InlineData(1, "F", "s₁ = 0, n₁ = 2; s₂ = −1/3, n₂ = 1", "⟦f (t) = 6((1/3)t − 1 + e^(−t/3))⟧")]
    [InlineData(2, "Y", "s₁ = 3, n₁ = 2; s₂ = −2, n₂ = 1", "⟦y (t) = (2/25)(e^(−2t) + e^(3t)(5t − 1))⟧")]
    public void TheOriginals_FollowStyleSection1(int number, string image, string poles, string result)
    {
        List<string> texts = Texts(number);

        Assert.Equal($"# Zadanie {number}", texts[0]);
        Assert.StartsWith($"= {image} (s) = ", texts[1], StringComparison.Ordinal);
        InOrder(texts, $"{image.ToLowerInvariant()}(t) = ?", "Zastosujemy metodę residuów: " + poles, "Res", "# Wynik", result, "# Uwagi", "1/(n−1)!", "# Sprawdzenie", "W10", "→ zgodne");
        Assert.Contains(texts, text => text.Contains('̸', StringComparison.Ordinal));
        Assert.Single(texts, text => text.Contains('⟦', StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(3, "z", "⟦2e^(−t)(1 + t)⟧")]
    [InlineData(4, "x", "⟦4 − (7/2)e^(−t/3) + (1/2)e^(−t)⟧")]
    [InlineData(5, "v", "⟦2e^(−2t)(1 + 4t)⟧")]
    [InlineData(6, "y", "⟦e^(−2t)(cos(3t) + (2/3)sin(3t))⟧")]
    public void TheEquations_FollowStyleSection2(int number, string unknown, string result)
    {
        List<string> texts = Texts(number);
        string capital = unknown.ToUpperInvariant();

        Assert.Equal($"# Zadanie {number}", texts[0]);
        InOrder(
            texts,
            $"= {unknown}(0⁺) = ",
            $"= {unknown}(t) = ?",
            "Rozpiszemy każdy element po kolei",
            $"= ℒ{{{unknown}(t)}} = {capital}(s)",
            $"{capital}(s)(",
            $"ℒ⁻¹{{",
            "# Wynik",
            result,
            "# Sprawdzenie",
            "zgodne z warunkiem początkowym");
        Assert.Single(texts, text => text.Contains('⟦', StringComparison.Ordinal));
        Assert.DoesNotContain(texts, text => text == "# " + Ui.LaplaceNotebookNotes);
    }

    [Fact]
    public void Order2_ChecksTheDerivative_WithTheCondition()
    {
        List<string> texts = Texts(5);

        InOrder(texts, "# Sprawdzenie", "= v(0⁺) = 2   — zgodne z warunkiem początkowym", "= v′(0⁺) = 4   — zgodne z warunkiem początkowym");
    }
}
