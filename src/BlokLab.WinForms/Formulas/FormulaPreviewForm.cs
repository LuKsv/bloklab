using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// A test window with sample formulas, to compare them with the same formulas on the website
/// (<c>dotnet run --project src/BlokLab.WinForms -- --wzory</c>); below them the steps of the Cramer solution of the
/// Ogata example (equations, matrices, text with references), as in the „Równania” tab of the website.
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
            Padding = new Padding(Theme.Space(4)),
        };
        foreach (string sample in Samples)
        {
            MathNode node = DisplayBuilder.FromExpr(ExprParser.Parse(sample).Value!);
            list.Controls.Add(new Label { Text = sample, AutoSize = true, Margin = new Padding(0, Theme.Space(3), 0, 0) });
            list.Controls.Add(new MathView { Node = node, Block = true, Width = 680, Height = 90 });
            list.Controls.Add(new MathView { Node = node, Block = false, AutoSize = true, Padding = new Padding(Theme.Space(1)) });
        }

        foreach (SolutionStep step in OgataSteps())
        {
            list.Controls.Add(new Label { Text = step.Title, AutoSize = true, Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold), Margin = new Padding(0, Theme.Space(3), 0, 0) });
            var view = new RichTextView { Content = step.Body, Width = 680 };
            view.Height = view.GetPreferredSize(new Size(680, 0)).Height;
            list.Controls.Add(view);
            foreach (MathNode formula in step.Formulas)
            {
                list.Controls.Add(new MathView { Node = formula, Block = true, Width = 680, Height = 140 });
            }
        }

        Controls.Add(list);
        ResumeLayout(performLayout: true);
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }

    /// <summary>The steps of the Cramer solution of <see cref="Ui.FormulaPreviewScript"/>.</summary>
    public static IReadOnlyList<SolutionStep> OgataSteps() =>
        CramerExplainer.Explain(BlokScriptParser.Parse(Ui.FormulaPreviewScript), "U", "Y").Steps;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }
}
