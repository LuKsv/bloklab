using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Help;

/// <summary>
/// The „O projekcie” window: what the program does, its version, who wrote it, for which course, and where the code is.
/// Built in the Visual Studio form designer (<c>AboutForm.Designer.cs</c>); the main window and the Laplace window open it
/// from the menu Pomoc.
/// </summary>
public sealed partial class AboutForm : Form
{
    private readonly ThemePalette _palette;

    /// <summary>A window; <paramref name="palette"/> is the colours of the program (the system theme when null).</summary>
    public AboutForm(ThemePalette? palette = null)
    {
        InitializeComponent();
        Icon = AppIcon.Load();
        _palette = palette ?? (Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light);
        versionLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.AboutVersionFormat, VersionText);
        Theme.Apply(this, _palette);
        foreach (Label quiet in (Label[])[versionLabel, .. Captions])
        {
            quiet.ForeColor = _palette.TextMuted;
        }
    }

    /// <summary>The version of the program as people write it, e.g. „0.1.0” (from <c>Directory.Build.props</c>).</summary>
    public static string VersionText
    {
        get
        {
            Version version = typeof(AboutForm).Assembly.GetName().Version ?? new Version(0, 0, 0);
            return string.Create(CultureInfo.InvariantCulture, $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}");
        }
    }

    /// <summary>Opens an address in the browser; tests put a fake here so that no browser starts.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Action<string> OpenLink { get; set; } = OpenInBrowser;

    /// <summary>The lines of the window as the user reads them: a caption and its value.</summary>
    internal IEnumerable<(string Caption, string Value)> Details =>
        Captions.Zip<Label, Control>([authorValue, schoolValue, facultyValue, fieldValue, courseValue, teacherValue, yearValue, repositoryLink])
            .Select(pair => (pair.First.Text, pair.Second.Text));

    /// <summary>The link to the repository.</summary>
    internal LinkLabel RepositoryLink => repositoryLink;

    /// <summary>The „Zamknij” button.</summary>
    internal Button CloseButton => closeButton;

    private Label[] Captions => [authorCaption, schoolCaption, facultyCaption, fieldCaption, courseCaption, teacherCaption, yearCaption, repositoryCaption];

    /// <summary>
    /// Opens the repository in the browser. Returns false when that failed (no browser, or Windows refused to start it);
    /// the caller then shows the address instead.
    /// </summary>
    internal bool OpenRepository()
    {
        try
        {
            OpenLink(Ui.AboutRepositoryUrl);
            return true;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return false;
        }
    }

    private static void OpenInBrowser(string address) =>
        Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();

    private void repositoryLink_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        if (!OpenRepository())
        {
            MessageBox.Show(this, string.Format(CultureInfo.CurrentCulture, Ui.AboutLinkFailed, Ui.AboutRepositoryUrl), Ui.AboutWindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void markPanel_Paint(object? sender, PaintEventArgs e) =>
        BrandMark.Draw(e.Graphics, new RectangleF(0, 0, markPanel.ClientSize.Width, markPanel.ClientSize.Height), _palette.IsDark ? BrandStyle.Dark : BrandStyle.Light);
}
