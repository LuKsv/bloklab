using System.Collections.Immutable;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Editing.Tests.Circuits;

public sealed class CircuitValuesTests
{
    private static CircuitEditor Task3()
    {
        CircuitEditor editor = new();
        Assert.Empty(editor.LoadText("e 1 0\nC 1 2\nR 2 0\nwyjście: uC"));
        return editor;
    }

    private static TimeExpr Time(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out _));
        return function;
    }

    [Fact]
    public void ChoosingTheOutput_ChangesTheLineWyjscie()
    {
        CircuitEditor editor = Task3();

        editor.SetOutput(CircuitOutput.VoltageOf("R"));
        Assert.Contains("wyjście: u(R)", editor.Text, StringComparison.Ordinal);

        editor.SetOutput(CircuitOutput.CurrentOf("C"));
        Assert.Contains("wyjście: i(C)", editor.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void SetValue_GivesANumberInTheText()
    {
        CircuitEditor editor = Task3();

        Assert.True(editor.SetValue("R", 2));
        Assert.True(editor.SetValue("C", BlockValues.Parse("1/2")));

        Assert.Contains("R = 2", editor.Text, StringComparison.Ordinal);
        Assert.Contains("C = 1/2", editor.Text, StringComparison.Ordinal);
        Assert.False(editor.SetValue("e", 2));
        Assert.False(editor.SetValue("R", 0));
    }

    [Fact]
    public void SetForcing_WritesTheSourceLine_AndAsksForTheResponse()
    {
        CircuitEditor editor = Task3();

        Assert.True(editor.SetForcing("e", Time("u0*e^(-t/(R*C))")));

        CircuitTask? task = CircuitScript.Parse(editor.Text, out ImmutableArray<CircuitScriptError> errors);
        Assert.Empty(errors);
        Assert.NotNull(task!.Forcing);
        Assert.True(task.Questions.HasFlag(CircuitQuestion.Response));
        Assert.Contains("e(t) = ", editor.Text, StringComparison.Ordinal);

        editor.SetForcing("e", null);
        Assert.DoesNotContain("e(t) = ", editor.Text, StringComparison.Ordinal);
        Assert.False(editor.SetForcing("R", null));
    }

    [Fact]
    public void SetInitialValue_WritesTheCondition()
    {
        CircuitEditor editor = Task3();

        Assert.True(editor.SetInitialValue("C", 1));
        Assert.Contains("uC(0) = 1", editor.Text, StringComparison.Ordinal);

        editor.SetInitialValue("C", null);
        Assert.DoesNotContain("uC(0)", editor.Text, StringComparison.Ordinal);
        Assert.False(editor.SetInitialValue("R", 1));
    }

    [Fact]
    public void TheValues_AreUndone()
    {
        CircuitEditor editor = Task3();
        string before = editor.Text;
        editor.SetValue("R", 5);

        editor.Undo();

        Assert.Equal(before, editor.Text);
    }

    [Theory]
    [InlineData("R 1 2", "u_R = R·i_R;  Z = R")]
    [InlineData("L 1 2", "u_L = L·di_L/dt;  Z = Ls")]
    [InlineData("C 1 2", "i_C = C·du_C/dt;  Z = 1/(Cs)")]
    [InlineData("R 1 2 2", "u_R = 2·i_R;  Z = 2")]
    public void PartEquation_ShowsTheLawAndTheImpedance(string line, string expected)
    {
        CircuitTask? task = CircuitScript.Parse("e 1 0\n" + line + "\nR9 2 0\nwyjście: i(R9)", out ImmutableArray<CircuitScriptError> errors);
        Assert.Empty(errors);

        Assert.Equal(expected, PartEquation.Of(task!.Circuit.Parts[1]));
        Assert.Equal("u = e(t)", PartEquation.Of(task.Circuit.Parts[0]));
    }
}
