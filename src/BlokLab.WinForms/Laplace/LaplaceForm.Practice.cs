// Atrybuty dla projektanta.
using System.ComponentModel;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Okno działu Laplace’a: tryb ćwiczeń (LDZ-022); klasa częściowa.
public sealed partial class LaplaceForm
{
    /// <summary>The practice window opened from Zadanie → Ćwiczenia (null before the first opening or after it was closed).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (okno ćwiczeń).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LaplacePracticeForm? Practice { get; private set; }

    /// <summary>The menu item Zadanie → Ćwiczenia….</summary>
    // Pozycja menu „Ćwiczenia…”.
    internal ToolStripMenuItem PracticeItem => practiceMenuItem;

    /// <summary>Opens the practice window (or brings the open one to the front) with the first task.</summary>
    // Otwiera okno ćwiczeń.
    public LaplacePracticeForm OpenPractice()
    {
        // Już otwarte…
        if (Practice is { IsDisposed: false } open)
        {
            // …na wierzch.
            open.Activate();
            // To samo okno.
            return open;
        }

        // Nowe okno w motywie działu.
        var practice = new LaplacePracticeForm(Palette);
        // „Pokaż rozwiązanie”: zadanie w oknie działu i rozwiązanie.
        practice.SolutionRequested += (_, task) => ShowExample(task);
        // Zamknięte: bez odwołania.
        practice.FormClosed += (_, _) => Practice = null;
        // Zapamiętujemy.
        Practice = practice;
        // Pierwsze zadanie od razu.
        practice.NewTask();
        // Pokazujemy obok okna działu, gdy jest widoczne.
        if (Visible)
        {
            // Okno podrzędne.
            practice.Show(this);
        }

        // Okno ćwiczeń.
        return practice;
    }

    // Kliknięcie „Ćwiczenia…”.
    private void practiceMenuItem_Click(object? sender, EventArgs e) => OpenPractice();
}
