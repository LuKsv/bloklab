// Biblioteki: kolekcje, liczby, odczyt ze zdjęcia i okno zdjęcia.
using System.Collections.Immutable;
using System.Globalization;
using BlokLab.Engine.Photo;
using BlokLab.WinForms.Photo;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// File → Zadania z obrazu…: a photo of a page of tasks read by the AI client into the tasks of the window (LDZ-025).
public partial class LaplaceForm
{
    // Otwarte okno zdjęcia (albo null).
    private PhotoForm? _photoWindow;
    // Numery zadań, których model nie był pewien.
    private ImmutableSortedSet<int> _uncertainTasks = [];

    /// <summary>The item File → Zadania z obrazu….</summary>
    // Atrybut: projektant tego nie zapisuje (pozycja menu).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ToolStripMenuItem PhotoMenuItem => photoMenuItem;

    /// <summary>The numbers of the tasks the model was not sure of (marked in the list), until the next photo.</summary>
    // Atrybut: projektant tego nie zapisuje (niepewne zadania).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ImmutableSortedSet<int> UncertainTasks => _uncertainTasks;

    /// <summary>
    /// Opens the window of the photo (one at a time) with the instruction for tasks; the key and the consent are kept as for
    /// the diagrams (WIN-046). The tasks it reads go into this window.
    /// </summary>
    // Okno zdjęcia zadań.
    public PhotoForm ShowPhotoWindow(PhotoSettingsStore? store = null, Func<string, IDiagramRecognizer>? recognizerFactory = null)
    {
        // Już otwarte…
        if (_photoWindow is { IsDisposed: false } open)
        {
            // …na wierzch.
            open.Activate();
            // Zwracamy.
            return open;
        }

        // Nowe okno z odczytem zadań.
        var window = new PhotoForm(Palette, store ?? PhotoSettingsStore.ForCurrentUser(), recognizerFactory, TaskPhotoReading.Instance);
        // Po rozpoznaniu…
        window.ScriptRecognized += (_, recognized) =>
        {
            // …zadania…
            if (recognized is RecognizedTasks tasks)
            {
                // …do okna.
                OpenRecognized(tasks);
            }
        };
        // Po zamknięciu…
        window.FormClosed += (_, _) =>
        {
            // …zapominamy…
            _photoWindow = null;
            // …zwalniamy.
            window.Dispose();
        };
        // Zapamiętujemy.
        _photoWindow = window;
        // Pokazujemy.
        window.Show(this);
        // Zwracamy.
        return window;
    }

    /// <summary>
    /// Puts the tasks read from a photo into the window (a set on the left, or one task in the equation field) as unsaved
    /// changes, marks the uncertain ones and says what to check.
    /// </summary>
    // Wczytuje zadania rozpoznane ze zdjęcia.
    public void OpenRecognized(RecognizedTasks recognized)
    {
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(recognized);
        // Niepewne zadania (przed listą, bo ją opisują).
        _uncertainTasks = recognized.UncertainTasks;
        // Zadania do okna (bez oczekiwanych wyników).
        ShowTasks(recognized.Tasks, []);
        // Zmiana zadań.
        _document.Change();
        // Tytuł z gwiazdką.
        UpdateTitle();
        // Pasek stanu.
        statusLabel.Text = _uncertainTasks.IsEmpty
            ? Ui.LaplacePhotoLoaded
            : string.Format(CultureInfo.CurrentCulture, Ui.LaplacePhotoUncertainFormat, string.Join(", ", _uncertainTasks));
    }

    /// <summary>
    /// The welcome of the section (three slides, LDZ-026) when <paramref name="store"/> says it was never shown; then marks it
    /// shown. <paramref name="show"/> shows the slides (the program: a dialog). True when they were shown now.
    /// </summary>
    // Powitanie działu przy pierwszym otwarciu.
    public bool OfferWelcome(Help.WelcomeStore store, Action<Help.WelcomeForm>? show = null)
    {
        // Magazyn nie może być null.
        ArgumentNullException.ThrowIfNull(store);
        // Już było…
        if (!store.ShouldShow)
        {
            // …nic.
            return false;
        }

        // Slajdy działu.
        using var slides = new Help.WelcomeForm(Palette, Help.WelcomeSlide.Laplace);
        // Pokazujemy (domyślnie modalnie nad tym oknem).
        (show ?? (window => window.ShowDialog(this)))(slides);
        // Zapamiętujemy.
        _ = store.MarkShown();
        // Pokazane.
        return true;
    }

    /// <summary>Pomoc → „Jak zapisywać zadania”: the table of the notation; <paramref name="show"/> shows it (the program: a dialog).</summary>
    // Okno z tabelą zapisu.
    public void ShowNotation(Action<NotationForm>? show = null)
    {
        // Okno.
        using var window = new NotationForm(Palette);
        // Pokazujemy.
        (show ?? (form => form.ShowDialog(this)))(window);
    }

    // Menu „Jak zapisywać zadania”.
    private void notationMenuItem_Click(object? sender, EventArgs e) => ShowNotation();

    // Menu „Zadania z obrazu…”.
    private void photoMenuItem_Click(object? sender, EventArgs e) => ShowPhotoWindow();
}
