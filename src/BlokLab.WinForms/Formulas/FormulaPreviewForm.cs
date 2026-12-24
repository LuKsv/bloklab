// Przestrzenie nazw: wzory, parsowanie, równania, BlokScript, rozwiązania, motywy.
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// A test window with sample formulas, to compare them with the same formulas on the website
/// (<c>dotnet run --project src/BlokLab.WinForms -- --wzory</c>); below them the steps of the Cramer solution of the
/// Ogata example (equations, matrices, text with references), as in the „Równania” tab of the website.
/// </summary>
// Okno podglądu wzorów (do sprawdzania wyglądu); klasa częściowa, dziedziczy po Form.
public sealed partial class FormulaPreviewForm : Form
{
    /// <summary>The sample formulas, typed as on the website's “Wyrażenie” page.</summary>
    // Przykładowe wzory.
    public static IReadOnlyList<string> Samples { get; } =
    [
        "G1G2/(1+G1G2H1)",
        "ω_n^2/(s^2+2ζω_n s+ω_n^2)",
        "K/(Ts+1)",
        "(1/(s+1))^2 - 3/4*G1",
        "1/(1 + 1/(s+2)) + 0,5K_p",
    ];

    /// <summary>A window with every sample, block and inline, in the theme of Windows.</summary>
    // Konstruktor.
    public FormulaPreviewForm()
    {
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Wstrzymujemy układ.
        SuspendLayout();
        // Wypełnienie listy.
        list.Padding = new Padding(Theme.Space(4));
        // Przykładowe kontrolki.
        AddControlSamples();
        // Dla każdego wzoru…
        foreach (string sample in Samples)
        {
            // …drzewo wzoru…
            MathNode node = DisplayBuilder.FromExpr(ExprParser.Parse(sample).Value!);
            // …tekst…
            list.Controls.Add(new Label { Text = sample, AutoSize = true, Margin = new Padding(0, Theme.Space(3), 0, 0) });
            // …wzór wyświetlany…
            list.Controls.Add(new MathView { Node = node, Block = true, Width = 680, Height = 90 });
            // …wzór w linii.
            list.Controls.Add(new MathView { Node = node, Block = false, AutoSize = true, Padding = new Padding(Theme.Space(1)) });
        }

        // Dla każdego kroku przykładu z Ogaty…
        foreach (SolutionStep step in OgataSteps())
        {
            // …tytuł…
            list.Controls.Add(new Label { Text = step.Title, AutoSize = true, Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold), Margin = new Padding(0, Theme.Space(3), 0, 0) });
            // …treść kroku…
            var view = new RichTextView { Content = step.Body, Width = 680 };
            // …wysokość…
            view.Height = view.GetPreferredSize(new Size(680, 0)).Height;
            // …dodajemy…
            list.Controls.Add(view);
            // …dla każdego wzoru kroku…
            foreach (MathNode formula in step.Formulas)
            {
                // …wzór.
                list.Controls.Add(new MathView { Node = formula, Block = true, Width = 680, Height = 140 });
            }
        }

        // Wznawiamy układ.
        ResumeLayout(performLayout: true);
        // Motyw systemowy.
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }

    // Buttons and cards of the new look (D21), to see their states next to the formulas.
    private void AddControlSamples()
    {
        // Nagłówek.
        list.Controls.Add(new Label { Text = Ui.PreviewControlsHeading, AutoSize = true, Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold) });
        // Wiersz.
        var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        // Przycisk wyróżniony.
        row.Controls.Add(new Controls.AccentButton { Text = Ui.PreviewAccentButton, AccessibleName = Ui.PreviewAccentButton });
        // Przycisk wyłączony.
        row.Controls.Add(new Controls.AccentButton { Text = Ui.PreviewDisabledButton, AccessibleName = Ui.PreviewDisabledButton, Enabled = false });
        // Karta.
        var card = new Controls.CardPanel { Interactive = true, Size = new Size(320, 110), AccessibleName = Ui.PreviewCardTitle };
        // Tytuł karty.
        card.Controls.Add(new Label { Text = Ui.PreviewCardTitle, AutoSize = true, Font = new Font(Theme.UiFontFamily, 11F, FontStyle.Bold), Location = card.DisplayRectangle.Location });
        // Tekst karty.
        card.Controls.Add(new Label { Text = Ui.PreviewCardText, AutoSize = false, Size = new Size(260, 40), Location = new Point(card.DisplayRectangle.X, card.DisplayRectangle.Y + 28) });
        // Dodajemy kartę.
        row.Controls.Add(card);
        // Wiersz ikon.
        FlowLayoutPanel icons = new() { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        // Kolor ikon.
        Color ink = Theme.SystemPrefersDark() ? Theme.Dark.Text : Theme.Light.Text;
        // Dla każdego działu…
        foreach (Start.StartSection section in Enum.GetValues<Start.StartSection>())
        {
            // …ikona.
            icons.Controls.Add(new PictureBox { Image = Icons.SectionIcons.Render(section, 64, ink), SizeMode = PictureBoxSizeMode.AutoSize, Margin = new Padding(8) });
        }

        // Dodajemy wiersz.
        list.Controls.Add(row);
        // Dodajemy ikony.
        list.Controls.Add(icons);
    }

    /// <summary>The steps of the Cramer solution of <see cref="Ui.FormulaPreviewScript"/>.</summary>
    // Kroki przykładu z Ogaty (metoda Cramera).
    public static IReadOnlyList<SolutionStep> OgataSteps() =>
        CramerExplainer.Explain(BlokScriptParser.Parse(Ui.FormulaPreviewScript), "U", "Y").Steps;

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw (także ramka okna).
        Theme.Apply(this, Theme.Resolve(ThemeMode.System, Theme.SystemPrefersDark()));
    }
}
