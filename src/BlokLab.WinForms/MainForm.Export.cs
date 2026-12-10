using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Export;

namespace BlokLab.WinForms;

// File → Export the picture (PNG, SVG), Copy the picture, Copy the solution (WIN-017).
public sealed partial class MainForm
{
    /// <summary>Writes the picture of the diagram to <paramref name="path"/>: SVG for <c>.svg</c>, otherwise PNG; returns a message on failure, otherwise null.</summary>
    public string? ExportPicture(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            if (Editor.Diagram.Elements.IsEmpty)
            {
                return Ui.ExportNothing;
            }

            if (string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase))
            {
                File.WriteAllText(path, DiagramSvgWriter.Write(Editor.Diagram), new System.Text.UTF8Encoding(false));
            }
            else
            {
                using Bitmap picture = DiagramImage.Render(Editor.Diagram, Theming.Theme.Light);
                picture.Save(path, ImageFormat.Png);
            }

            ShowNotice(string.Format(Ui.FileSaved, Path.GetFileName(path)));
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ExternalException)
        {
            return Ui.FileCannotWrite;
        }
    }

    /// <summary>Puts the picture of the diagram (light, as for a report) on the clipboard; false when there is nothing to copy or the clipboard is busy.</summary>
    public bool CopyPicture()
    {
        if (Editor.Diagram.Elements.IsEmpty)
        {
            ShowNotice(Ui.ExportNothing);
            return false;
        }

        try
        {
            using Bitmap picture = DiagramImage.Render(Editor.Diagram, Theming.Theme.Light);
            Clipboard.SetImage(picture);
            ShowNotice(Ui.Copied);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    /// <summary>The solution of the selected pair of signals as Markdown (formulas in LaTeX), or null when nothing is solved.</summary>
    public string? SolutionAsMarkdown() =>
        Solutions.SelectedPair is { } pair ? SolutionMarkdownWriter.Write(pair.Mason) + Environment.NewLine + Environment.NewLine + SolutionMarkdownWriter.Write(pair.Equations) : null;

    /// <summary>Copies the solution as Markdown to the clipboard; says „Nie ma czego kopiować” when nothing is solved.</summary>
    public bool CopySolution()
    {
        if (SolutionAsMarkdown() is not { } text)
        {
            ShowNotice(Ui.ExportNothing);
            return false;
        }

        bool copied = WindowsClipboard.SetText(text);
        ShowNotice(copied ? Ui.Copied : Ui.ExportNothing);
        return copied;
    }

    private void exportMenuItem_Click(object? sender, EventArgs e)
    {
        if (Editor.Diagram.Elements.IsEmpty)
        {
            ShowNotice(Ui.ExportNothing);
            return;
        }

        using var dialog = new SaveFileDialog { Title = Ui.ExportTitle, Filter = Ui.ExportFilter, DefaultExt = "png", AddExtension = true, FileName = SuggestedFileName(), OverwritePrompt = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ReportError(ExportPicture(dialog.FileName));
        }
    }

    private void copyPictureMenuItem_Click(object? sender, EventArgs e) => CopyPicture();

    private void copySolutionMenuItem_Click(object? sender, EventArgs e) => CopySolution();
}
