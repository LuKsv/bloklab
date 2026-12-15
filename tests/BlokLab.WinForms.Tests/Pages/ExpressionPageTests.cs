using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>The „Wyrażenie” window without showing it: what each input makes it display.</summary>
public sealed class ExpressionPageTests : IDisposable
{
    private readonly List<string> _clipboard = [];
    private readonly ExpressionPage _page;

    // Without a window around it (a window that is not shown makes every control invisible and every click a no-op).
    public ExpressionPageTests()
    {
        _page = new ExpressionPage(text =>
        {
            _clipboard.Add(text);
            return true;
        })
        { Size = new Size(900, 700) };
    }

    public void Dispose() => _page.Dispose();

    private void Type(string text) => _page.Input.Text = text;

    [Fact]
    public void SumOfFractions_ShowsBothFormulas()
    {
        Type("1/(s+1) + 1/(s+2)");

        // (2s + 3)/(s² + 3s + 2), built independently of the window.
        Polynomial s = Polynomial.Of(Symbol.S);
        MathNode expected = DisplayBuilder.FromRational(new RationalFunction((2 * s) + 3, s.Pow(2) + (3 * s) + 2));
        Assert.Equal(expected, _page.SimplifiedCard.Node);
        Assert.Equal("(2s + 3)/(s² + 3s + 2)", UnicodeFormatter.Format(_page.SimplifiedCard.Node!));
        Assert.Equal("1/(s + 1) + 1/(s + 2)", UnicodeFormatter.Format(_page.TypedCard.Node!));
        Assert.Equal(Ui.ExpressionSimplified, _page.SimplifiedCard.Title);
        Assert.Equal(Ui.ExpressionAsTyped, _page.TypedCard.Title);
        Assert.False(_page.ShowsError);
        Assert.False(_page.ShowsHint);
        Assert.False(_page.Field.Invalid);
    }

    [Fact]
    public void Unfinished_ShowsMessageAndMarksTheEnd_InTheFieldToo()
    {
        Type("1/(s+");

        Assert.True(_page.ShowsError);
        Assert.Contains("urywa się", _page.ErrorView.Message, StringComparison.Ordinal);
        Assert.Equal(5, _page.ErrorView.Position);
        Assert.Equal(("1/(s+", " ", ""), (_page.ErrorView.Before, _page.ErrorView.At, _page.ErrorView.After));
        Assert.True(_page.Field.Invalid);
        Assert.Equal(5, _page.Field.MarkPosition);
        Assert.Null(_page.SimplifiedCard.Node);
        Assert.Null(_page.TypedCard.Node);
    }

    [Fact]
    public void ExtraParenthesis_MarksThatCharacter()
    {
        Type("1/(s+1))");

        Assert.Equal(("1/(s+1)", ")", ""), (_page.ErrorView.Before, _page.ErrorView.At, _page.ErrorView.After));
        Assert.Equal(Ui.ExpressionErrorAt + ": 1/(s+1)[)]", _page.ErrorView.AccessibleDescription);
        Assert.Equal(AccessibleRole.Alert, _page.ErrorView.AccessibleRole);
    }

    [Fact]
    public void DivisionByZero_ExplainedWithoutMark_TypedStillShown()
    {
        Type("1/(s-s)");

        Assert.Equal(Ui.ExpressionDivideByZero, _page.ErrorView.Message);
        Assert.Null(_page.ErrorView.Source);
        Assert.Null(_page.Field.MarkPosition);
        Assert.NotNull(_page.TypedCard.Node);
        Assert.Null(_page.SimplifiedCard.Node);
    }

    [Fact]
    public void Empty_ShowsHint_AndClearsEverything()
    {
        Type("1/(s+");
        Type("");

        Assert.True(_page.ShowsHint);
        Assert.False(_page.ShowsError);
        Assert.False(_page.Field.Invalid);
        Assert.Null(_page.Field.MarkPosition);
        Assert.Null(_page.TypedCard.Node);
    }

    [Fact]
    public void ExampleChip_FillsTheFieldAndShowsTheResult()
    {
        Assert.Equal(Ui.ExpressionExamples, _page.ExampleButtons.Select(b => b.Text));

        _page.ExampleButtons[1].PerformClick();

        Assert.Equal(Ui.ExpressionExamples[1], _page.Input.Text);
        Assert.NotNull(_page.SimplifiedCard.Node);
    }

    [Fact]
    public void CopyButtons_PutTextAndLatexOnTheClipboard()
    {
        Type("1/(s+1)");

        _page.SimplifiedCard.CopyTextButton!.PerformClick();
        _page.SimplifiedCard.CopyLatexButton!.PerformClick();

        Assert.Equal(["1/(s + 1)", @"\frac{1}{s + 1}"], _clipboard);
        Assert.Equal(Ui.Copied, _page.SimplifiedCard.CopyStatus);
        Assert.Null(_page.TypedCard.CopyTextButton);
    }

    [Fact]
    public void CopyFailure_IsExplained_StatusClearsWithNewFormula()
    {
        using var page = new ExpressionPage(_ => false);
        page.Input.Text = "1/s";

        page.SimplifiedCard.CopyTextButton!.PerformClick();

        Assert.Equal(Ui.CopyFailedWindows, page.SimplifiedCard.CopyStatus);
        page.Input.Text = "2/s";
        Assert.Equal("", page.SimplifiedCard.CopyStatus);
    }

    [Fact]
    public void Layout_ResultsBelowTheField_InAColumnLikeTheWebsite()
    {
        Type("1/(s+1)");
        _page.PerformLayout();

        Assert.True(_page.Field.Bottom < _page.TypedCard.Top);
        Assert.True(_page.TypedCard.Bottom < _page.SimplifiedCard.Top);
        Assert.Equal(_page.Field.Left, _page.TypedCard.Left);
        Assert.Equal(_page.Field.Width, _page.SimplifiedCard.Width);
        Assert.True(_page.SimplifiedCard.MathView.Height >= _page.SimplifiedCard.MathView.Box!.Height);
        Assert.True(_page.Field.Width <= _page.LogicalToDeviceUnits(768));
    }

    [Fact]
    public void EveryFocusableControl_HasAnAccessibleName()
    {
        Type("1/(s+1)");

        Control[] focusable = [.. Descendants(_page).Where(c => c is TextBoxBase or ButtonBase)];

        Assert.NotEmpty(focusable);
        Assert.All(focusable, c => Assert.False(string.IsNullOrEmpty(c.AccessibleName), $"{c.GetType().Name} \"{c.Text}\" has no accessible name."));
    }

    [Fact]
    public void Theme_ColoursTheSelfPaintedControls()
    {
        Theme.Apply(_page, Theme.Dark);

        Assert.Equal(Theme.Dark.Bg, _page.BackColor);
        Assert.Equal(Theme.Dark.Surface, _page.Input.BackColor);
        Assert.Equal(BorderStyle.None, _page.Input.BorderStyle);
        Assert.Equal(Theme.Dark.Surface, _page.SimplifiedCard.MathView.BackColor);
        Assert.Equal(Theme.Dark.Text, _page.SimplifiedCard.MathView.ForeColor);
        Assert.All(Descendants(_page).OfType<MutedLabel>(), l => Assert.Equal(Theme.Dark.TextMuted, l.ForeColor));
    }

    [Fact]
    public void SelfPaintedControls_DrawThemeColors()
    {
        Theme.Apply(_page, Theme.Dark);
        Type("1/(s+");
        _page.PerformLayout();
        ErrorView error = _page.ErrorView;
        using var image = new Bitmap(error.Width, error.Height);

        error.DrawToBitmap(image, new Rectangle(Point.Empty, error.Size));

        Assert.Equal(Theme.Dark.ErrorBg.ToArgb(), image.GetPixel(error.Width / 2, 2).ToArgb());
        Assert.Equal(Theme.Dark.HlReplaced.ToArgb(), image.GetPixel(1, error.Height / 2).ToArgb());
        Assert.Equal(Theme.Dark.ErrorBg.ToArgb(), image.GetPixel(error.Width - 2, error.Height / 2).ToArgb());
    }

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));
}
