// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Część okna „Jak zapisywać zadania” tworzona przez projektanta.
partial class NotationForm
{
    // Kontener komponentów.
    private System.ComponentModel.IContainer components = null;

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne i są komponenty…
        if (disposing && (components != null))
        {
            // …zwalniamy je.
            components.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // Kontrolki okna (kod projektanta).
    private void InitializeComponent()
    {
        // Tabela zapisu i jej trzy kolumny.
        notationList = new System.Windows.Forms.ListView();
        typedColumn = new System.Windows.Forms.ColumnHeader();
        meaningColumn = new System.Windows.Forms.ColumnHeader();
        shownColumn = new System.Windows.Forms.ColumnHeader();
        // Przycisk zamknięcia.
        closeButton = new System.Windows.Forms.Button();
        // Wstrzymujemy układ.
        SuspendLayout();
        //
        // notationList: tabela „co wpisać — znaczenie — jak wygląda”
        //
        notationList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { typedColumn, meaningColumn, shownColumn });
        // Wypełnia okno, cały wiersz zaznaczany.
        notationList.Dock = System.Windows.Forms.DockStyle.Fill;
        notationList.FullRowSelect = true;
        // Widok szczegółów z siatką.
        notationList.GridLines = true;
        notationList.View = System.Windows.Forms.View.Details;
        // Nazwa i czcionka.
        notationList.Name = "notationList";
        notationList.Font = new System.Drawing.Font("Segoe UI", 11F);
        //
        // typedColumn, meaningColumn, shownColumn: kolumny tabeli
        //
        typedColumn.Text = Ui.LaplaceNotationColumnTyped;
        typedColumn.Width = 280;
        // Znaczenie.
        meaningColumn.Text = Ui.LaplaceNotationColumnMeaning;
        meaningColumn.Width = 380;
        // Jak wygląda.
        shownColumn.Text = Ui.LaplaceNotationColumnShown;
        shownColumn.Width = 220;
        //
        // closeButton: „Zamknij” (także Esc)
        //
        closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        // Na dole okna.
        closeButton.Dock = System.Windows.Forms.DockStyle.Bottom;
        closeButton.Height = 36;
        // Nazwa i napis.
        closeButton.Name = "closeButton";
        closeButton.Text = Ui.LaplaceNotationClose;
        //
        // NotationForm: okno „Jak zapisywać zadania”
        //
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        // Esc zamyka.
        CancelButton = closeButton;
        ClientSize = new System.Drawing.Size(920, 640);
        // Kontrolki: tabela i przycisk.
        Controls.Add(notationList);
        Controls.Add(closeButton);
        // Nazwa, położenie i tytuł.
        Name = "NotationForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = Ui.LaplaceNotationTitle;
        // Wznawiamy układ.
        ResumeLayout(false);
    }

    // Pola kontrolek: tabela i kolumny.
    private System.Windows.Forms.ListView notationList;
    private System.Windows.Forms.ColumnHeader typedColumn;
    private System.Windows.Forms.ColumnHeader meaningColumn;
    private System.Windows.Forms.ColumnHeader shownColumn;
    // Przycisk zamknięcia.
    private System.Windows.Forms.Button closeButton;
}
