namespace BlokLab.WinForms;

/// <summary>The main window. For now an empty window with the title and the logo (WIN-020).</summary>
public sealed class MainForm : Form
{
    public MainForm()
    {
        SuspendLayout();
        Text = Ui.AppName;
        Icon = AppIcon.Load();
        // Sizes below are at 96 DPI (100%); Windows Forms scales them to the monitor (PerMonitorV2).
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 480);
        ClientSize = new Size(1024, 700);
        ResumeLayout(performLayout: false);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
