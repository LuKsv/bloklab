using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>The code and data fields of „Tekst” and „Zadania” use a fixed-width font that fits eight lines in 180 px.</summary>
public sealed class CodeFieldFontTests
{
    [Fact]
    public void TextWindow_ScriptBox_HasAFixedWidthFont()
    {
        using var window = new TextForm(Theme.Light);

        AssertCodeFont(window.ScriptBox.Font);
    }

    [Fact]
    public void TasksWindow_InputBox_HasAFixedWidthFont()
    {
        using var window = new TasksForm(Theme.Light);

        AssertCodeFont(window.InputBox.Font);
    }

    private static void AssertCodeFont(Font font)
    {
        Assert.Equal(Theme.CodeFontFamily, font.FontFamily.Name);
        TextFormatFlags flags = TextFormatFlags.NoPadding;
        int narrow = TextRenderer.MeasureText("iiiiiiiiii", font, Size.Empty, flags).Width;
        int wide = TextRenderer.MeasureText("WWWWWWWWWW", font, Size.Empty, flags).Width;
        Assert.Equal(wide, narrow);
        Assert.True(font.Height * 8 <= 180, $"Line height {font.Height} px: fewer than 8 lines fit in 180 px.");
    }
}
