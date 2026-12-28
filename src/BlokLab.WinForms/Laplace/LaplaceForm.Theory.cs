// Biblioteki: atrybuty projektanta, liczby, rozwiązania, kontrolki i panel rozwiązania.
using System.ComponentModel;
using System.Globalization;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Solving;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Wstęp teoretyczny (LDZ-033): „Dodaj wstęp teoretyczny” i poziom w pasku stanu, zwijany wstęp nad rozwiązaniem.
public partial class LaplaceForm
{
    // Wstęp włączony.
    private bool _theoryIntro;
    // Poziom wstępu (0…3).
    private int _theoryLevel = TheoryIntroLevels.Default;

    /// <summary>True when „Dodaj wstęp teoretyczny” is on: the introduction is shown above the solution and goes to the PDF.</summary>
    // Atrybut: projektant tego nie zapisuje (wstęp teoretyczny).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool TheoryIntroShown
    {
        // Bieżący stan.
        get => _theoryIntro;
        // Nowy stan…
        set
        {
            // …zapamiętany…
            _theoryIntro = value;
            // …pasek stanu…
            ShowTheoryChoice();
            // …i rozwiązanie jeszcze raz.
            ShowSolvedAgain();
        }
    }

    /// <summary>The level of the introduction: 0 „Same wzory”, 1 „Wzory z wyjaśnieniem”, 2 „Z wyprowadzeniami”, 3 „Pełny”.</summary>
    // Atrybut: projektant tego nie zapisuje (poziom wstępu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int TheoryIntroLevel
    {
        // Bieżący poziom.
        get => _theoryLevel;
        // Nowy poziom…
        set
        {
            // …w zakresie…
            _theoryLevel = TheoryIntroLevels.Clamp(value);
            // …pasek stanu…
            ShowTheoryChoice();
            // …i rozwiązanie jeszcze raz, gdy wstęp jest pokazany.
            if (_theoryIntro)
            {
                // Ponownie.
                ShowSolvedAgain();
            }
        }
    }

    /// <summary>The switch „Wstęp: …” of the status bar.</summary>
    // Atrybut: projektant tego nie zapisuje (przełącznik).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolStripDropDownButton TheoryDropDown => theoryDropDown;

    /// <summary>The item Plik → „Zapisz PDF”, which asks where the introduction goes when it is on.</summary>
    // Atrybut: projektant tego nie zapisuje (pozycja menu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolStripMenuItem SavePdfMenuItem => savePdfMenuItem;

    /// <summary>The introduction shown above the solution, or null.</summary>
    // Atrybut: projektant tego nie zapisuje (wstęp w rozwiązaniu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TheoryIntroView? TheoryIntro => _results.Controls.OfType<TheoryIntroView>().FirstOrDefault();

    /// <summary>
    /// Asks where the PDF of a set puts the introduction: true „raz na początku”, false „przy każdym zadaniu”, null when
    /// the saving was cancelled (the window <see cref="PdfIntroForm"/>; a test may answer instead).
    /// </summary>
    // Atrybut: projektant tego nie zapisuje (pytanie o wstęp w PDF).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<bool?>? AskIntroOnce { get; set; }

    // Poziomy w kolejności w menu.
    private ToolStripMenuItem[] TheoryLevelItems => [theoryFormulasMenuItem, theoryExplainedMenuItem, theoryDerivationsMenuItem, theoryFullMenuItem];

    // Pokazuje wybór w pasku stanu: zaznaczenia i napis.
    private void ShowTheoryChoice()
    {
        // Pole wyboru.
        theoryIntroMenuItem.Checked = _theoryIntro;
        // Każdy poziom…
        for (int i = 0; i < TheoryLevelItems.Length; i++)
        {
            // …zaznaczony, gdy wybrany.
            TheoryLevelItems[i].Checked = i == _theoryLevel;
        }

        // Napis: poziom albo „brak”.
        theoryDropDown.Text = _theoryIntro ? string.Format(CultureInfo.CurrentCulture, Ui.LaplaceTheoryDropDownFormat, TheoryIntroLevels.NameOf(_theoryLevel)) : Ui.LaplaceTheoryOff;
    }

    // Dodaje zwijany wstęp nad rozwiązaniem, gdy włączony.
    private void AddTheoryIntro(StackPanel content, Solution solution)
    {
        // Wyłączony…
        if (!_theoryIntro)
        {
            // …nic.
            return;
        }

        // Widok wstępu.
        var view = new TheoryIntroView(TheoryIntroLevels.Intro(solution, _theoryLevel), WindowsClipboard.SetText);
        // Po zwinięciu układ od nowa.
        view.Toggled += (_, _) => ArrangeResults();
        // Na górze rozwiązania.
        content.Controls.Add(view);
    }

    // Okno wyboru miejsca wstępu w PDF; null: anulowano.
    private bool? AskIntroWithDialog()
    {
        // Okno.
        using var dialog = new PdfIntroForm(Palette);
        // Zapis: wybór, inaczej null.
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Once : null;
    }

    // „Dodaj wstęp teoretyczny”: przełącza.
    private void theoryIntroMenuItem_Click(object? sender, EventArgs e) => TheoryIntroShown = !TheoryIntroShown;

    // Poziom wstępu: wybiera go i włącza wstęp.
    private void theoryLevelMenuItem_Click(object? sender, EventArgs e)
    {
        // Poziom klikniętej pozycji.
        TheoryIntroLevel = Array.IndexOf(TheoryLevelItems, sender);
        // Wybór poziomu włącza wstęp.
        TheoryIntroShown = true;
    }
}
