// Biblioteka z formatami obrazów.
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Export;

// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

// File → Export the picture (PNG, SVG), Copy the picture, Copy the solution (WIN-017).
public sealed partial class MainForm
{
    /// <summary>Writes the picture of the diagram to <paramref name="path"/>: SVG for <c>.svg</c>, otherwise PNG; returns a message on failure, otherwise null.</summary>
    // Zapisuje rysunek schematu do pliku PNG albo SVG; zwraca komunikat błędu albo null.
    public string? ExportPicture(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Próbujemy zapisać…
        try
        {
            // …pusty schemat…
            if (Editor.Diagram.Elements.IsEmpty)
            {
                // …nie ma czego eksportować.
                return Ui.ExportNothing;
            }

            // Rozszerzenie .svg…
            if (string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase))
            {
                // …zapisujemy rysunek wektorowy (UTF-8 bez BOM).
                File.WriteAllText(path, DiagramSvgWriter.Write(Editor.Diagram), new System.Text.UTF8Encoding(false));
            }
            // Inaczej…
            else
            {
                // …rysujemy schemat na bitmapie…
                using Bitmap picture = DiagramImage.Render(Editor.Diagram, Theming.Theme.Light);
                // …i zapisujemy jako PNG.
                picture.Save(path, ImageFormat.Png);
            }

            // Komunikat o zapisie.
            ShowNotice(string.Format(Ui.FileSaved, Path.GetFileName(path)));
            // Brak błędu.
            return null;
        }
        // Błąd zapisu pliku…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ExternalException)
        {
            // …komunikat.
            return Ui.FileCannotWrite;
        }
    }

    /// <summary>Puts the picture of the diagram (light, as for a report) on the clipboard; false when there is nothing to copy or the clipboard is busy.</summary>
    // Kopiuje rysunek schematu do schowka.
    public bool CopyPicture()
    {
        // Pusty schemat…
        if (Editor.Diagram.Elements.IsEmpty)
        {
            // …komunikat…
            ShowNotice(Ui.ExportNothing);
            // …i fałsz.
            return false;
        }

        // Próbujemy…
        try
        {
            // …rysujemy schemat…
            using Bitmap picture = DiagramImage.Render(Editor.Diagram, Theming.Theme.Light);
            // …do schowka…
            Clipboard.SetImage(picture);
            // …komunikat…
            ShowNotice(Ui.Copied);
            // …sukces.
            return true;
        }
        // Schowek zajęty…
        catch (ExternalException)
        {
            // …fałsz.
            return false;
        }
    }

    /// <summary>The solution of the selected pair of signals as Markdown (formulas in LaTeX), or null when nothing is solved.</summary>
    // Rozwiązanie jako tekst Markdown (albo null, gdy brak).
    public string? SolutionAsMarkdown() =>
        Solutions.SelectedPair is { } pair ? SolutionMarkdownWriter.Write(pair.Mason) + Environment.NewLine + Environment.NewLine + SolutionMarkdownWriter.Write(pair.Equations) : null;

    /// <summary>Copies the solution as Markdown to the clipboard; says „Nie ma czego kopiować” when nothing is solved.</summary>
    // Kopiuje rozwiązanie do schowka.
    public bool CopySolution()
    {
        // Brak rozwiązania…
        if (SolutionAsMarkdown() is not { } text)
        {
            // …komunikat…
            ShowNotice(Ui.ExportNothing);
            // …i fałsz.
            return false;
        }

        // Do schowka.
        bool copied = WindowsClipboard.SetText(text);
        // Komunikat.
        ShowNotice(copied ? Ui.Copied : Ui.ExportNothing);
        // Czy się udało.
        return copied;
    }

    // Menu „Eksportuj”.
    private void exportMenuItem_Click(object? sender, EventArgs e)
    {
        // Pusty schemat…
        if (Editor.Diagram.Elements.IsEmpty)
        {
            // …komunikat…
            ShowNotice(Ui.ExportNothing);
            // …i koniec.
            return;
        }

        // Okno zapisu pliku.
        using var dialog = new SaveFileDialog { Title = Ui.ExportTitle, Filter = Ui.ExportFilter, DefaultExt = "png", AddExtension = true, FileName = SuggestedFileName(), OverwritePrompt = true };
        // Użytkownik wybrał plik…
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // …zapisujemy i pokazujemy ewentualny błąd.
            ReportError(ExportPicture(dialog.FileName));
        }
    }

    // Menu „Kopiuj rysunek”.
    private void copyPictureMenuItem_Click(object? sender, EventArgs e) => CopyPicture();

    // Menu „Kopiuj rozwiązanie”.
    private void copySolutionMenuItem_Click(object? sender, EventArgs e) => CopySolution();
}
