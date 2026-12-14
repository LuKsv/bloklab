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
public sealed partial class FormulaPreviewForm : Form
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
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        SuspendLayout();
        list.Padding = new Padding(Theme.Space(4));
        AddControlSamples();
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

        ResumeLayout(performLayout: true);
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }

    // Buttons and cards of the new look (D21), to see their states next to the formulas.
    private void AddControlSamples()
    {
        list.Controls.Add(new Label { Text = Ui.PreviewControlsHeading, AutoSize = true, Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold) });
        var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        row.Controls.Add(new Controls.AccentButton { Text = Ui.PreviewAccentButton, AccessibleName = Ui.PreviewAccentButton });
        row.Controls.Add(new Controls.AccentButton { Text = Ui.PreviewDisabledButton, AccessibleName = Ui.PreviewDisabledButton, Enabled = false });
        var card = new Controls.CardPanel { Interactive = true, Size = new Size(320, 110), AccessibleName = Ui.PreviewCardTitle };
        card.Controls.Add(new Label { Text = Ui.PreviewCardTitle, AutoSize = true, Font = new Font(Theme.UiFontFamily, 11F, FontStyle.Bold), Location = card.DisplayRectangle.Location });
        card.Controls.Add(new Label { Text = Ui.PreviewCardText, AutoSize = false, Size = new Size(260, 40), Location = new Point(card.DisplayRectangle.X, card.DisplayRectangle.Y + 28) });
        row.Controls.Add(card);
        FlowLayoutPanel icons = new() { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        Color ink = Theme.SystemPrefersDark() ? Theme.Dark.Text : Theme.Light.Text;
        foreach (Start.StartSection section in Enum.GetValues<Start.StartSection>())
        {
            icons.Controls.Add(new PictureBox { Image = Icons.SectionIcons.Render(section, 64, ink), SizeMode = PictureBoxSizeMode.AutoSize, Margin = new Padding(8) });
        }

        list.Controls.Add(row);
        list.Controls.Add(icons);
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
