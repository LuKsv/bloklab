// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

/// <summary>
/// The common frame of a section's main window (UX-021): a menu bar, a tool bar, a status bar and, between them, a tool panel on
/// the left and a work area with a side panel on the right. The block-diagram section (<see cref="MainForm"/>) fills the frame with the
/// palette, the canvas and the solution panel; another section (the electrical one, later) fills it with its own content without
/// rewriting the frame. Built in the Visual Studio form designer (<c>SectionShell.Designer.cs</c>); a derived window's designer shows these
/// controls as inherited ones.
/// </summary>
// Wspólna klasa bazowa okien działów (menu, pasek, panele); po niej dziedziczą MainForm i LaplaceForm.
public partial class SectionShell : Form
{
    /// <summary>An empty frame (also what the designer creates).</summary>
    // Konstruktor.
    public SectionShell()
    {
        // Kontrolki z projektanta.
        InitializeComponent();
    }

    /// <summary>The menu bar.</summary>
    // Menu.
    public MenuStrip MenuBar => menuStrip;

    /// <summary>The tool bar under the menu.</summary>
    // Pasek narzędzi.
    public ToolStrip ToolBar => toolStrip;

    /// <summary>The status bar at the bottom.</summary>
    // Pasek stanu.
    public StatusStrip StatusBar => statusStrip;

    /// <summary>The place of a section's tools (the palette of elements for block diagrams), on the left.</summary>
    // Panel narzędzi.
    public FlowLayoutPanel ToolPanel => palettePanel;

    /// <summary>The place of a section's main work area (the canvas), left of the side panel.</summary>
    // Obszar treści.
    public Panel ContentArea => canvasArea;

    /// <summary>The splitter between the tool panel and the rest.</summary>
    // Podział narzędzia / treść.
    public Controls.FlatSplitContainer ToolSplit => body;

    /// <summary>The splitter between the work area and the side panel (the solution), whose second panel is the side panel.</summary>
    // Podział treść / panel boczny.
    public Controls.FlatSplitContainer SideSplit => workspace;

    /// <summary>The side panel on the right (the solution for block diagrams).</summary>
    // Miejsce na panel boczny.
    public Control SidePanelHost => workspace.Panel2;

    /// <summary>True after Plik → „Zmień dział…”: the window closed so that the program shows the choice of a section again.</summary>
    // Atrybut: projektant nie pokazuje tej właściwości.
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ChangeSectionRequested { get; private set; }

    /// <summary>Closes the window (a section may still ask about unsaved changes) and asks the program for the choice of a section (Plik → „Zmień dział…”).</summary>
    // Zamyka okno i prosi o powrót do wyboru działu.
    public void ChangeSection()
    {
        // Prośba.
        ChangeSectionRequested = true;
        // Zamykamy.
        Close();
        // Zamknięcie anulowano…
        if (!IsDisposed && Visible)
        {
            // …prośba nieaktualna.
            ChangeSectionRequested = false;
        }
    }
}
