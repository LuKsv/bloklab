using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// A test window with sample formulas, to compare them with the same formulas on the website
/// (<c>dotnet run --project src/BlokLab.WinForms -- --wzory</c>).
/// </summary>
public sealed class FormulaPreviewForm : Form
{
    /// <summary>The sample formulas, typed as on the website's “Wyrażenie” page.</summary>
    public static IReadOnlyList<string> Samples { get; } =
    [
        "G1G2/(1+G1G2H1)",
        "ω_n^2/(s^2+2ζω_n s+ω_n^2)",
        "K/(Ts+1)",
        "(1/(s+1))^2 - 3/4*G1",
        "1/(1 + 1/(s+2)) + 0,5K_p",
    ];

    /// <summary>A window with every sample, block and inline, in the theme of Windows.</summary>
    public FormulaPreviewForm()
    {
        SuspendLayout();
        Text = Ui.FormulaPreviewTitle;
        Font = new Font(Theme.UiFontFamily, 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(760, 640);
        StartPosition = FormStartPosition.CenterScreen;

        var list = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(Theme.Space[4]),
        };
        foreach (string sample in Samples)
        {
            MathNode node = DisplayBuilder.FromExpr(ExprParser.Parse(sample).Value!);
            list.Controls.Add(new Label { Text = sample, AutoSize = true, Margin = new Padding(0, Theme.Space[3], 0, 0) });
            list.Controls.Add(new MathView { Node = node, Block = true, Width = 680, Height = 90 });
            list.Controls.Add(new MathView { Node = node, Block = false, AutoSize = true, Padding = new Padding(Theme.Space[1]) });
        }

        Controls.Add(list);
        ResumeLayout(performLayout: true);
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }
}
