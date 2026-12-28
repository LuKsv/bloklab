// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace
{
    // Część okna tworzona przez projektanta Visual Studio.
    partial class PdfIntroForm
    {
        #region Windows Form Designer generated code

        /// <summary>Required method for Designer support.</summary>
        // Buduje kontrolki okna.
        private void InitializeComponent()
        {
            // Objaśnienie.
            hintLabel = new System.Windows.Forms.Label();
            // „Raz na początku”.
            onceRadioButton = new System.Windows.Forms.RadioButton();
            // „Przy każdym zadaniu”.
            eachRadioButton = new System.Windows.Forms.RadioButton();
            // Pasek przycisków.
            buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Przycisk „Zapisz PDF”.
            saveButton = new System.Windows.Forms.Button();
            // Przycisk „Anuluj”.
            cancelButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ.
            buttonsPanel.SuspendLayout();
            // Okno.
            SuspendLayout();
            //
            // hintLabel: objaśnienie
            //
            hintLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            hintLabel.Name = "hintLabel";
            // Rozmiar.
            hintLabel.Size = new System.Drawing.Size(396, 32);
            // Kolejność.
            hintLabel.TabIndex = 0;
            // Napis.
            hintLabel.Text = Ui.LaplacePdfIntroHint;
            //
            // onceRadioButton: wstęp raz na początku (domyślnie)
            //
            onceRadioButton.Checked = true;
            // Pod objaśnieniem.
            onceRadioButton.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            onceRadioButton.Name = "onceRadioButton";
            // Rozmiar.
            onceRadioButton.Size = new System.Drawing.Size(396, 28);
            // Kolejność.
            onceRadioButton.TabIndex = 1;
            // Napis.
            onceRadioButton.Text = Ui.LaplacePdfIntroOnce;
            //
            // eachRadioButton: wstęp przy każdym zadaniu
            //
            eachRadioButton.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            eachRadioButton.Name = "eachRadioButton";
            // Rozmiar.
            eachRadioButton.Size = new System.Drawing.Size(396, 28);
            // Kolejność.
            eachRadioButton.TabIndex = 2;
            // Napis.
            eachRadioButton.Text = Ui.LaplacePdfIntroEach;
            //
            // buttonsPanel: przyciski od prawej
            //
            buttonsPanel.Controls.Add(cancelButton);
            // „Zapisz PDF”.
            buttonsPanel.Controls.Add(saveButton);
            // Na dole.
            buttonsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            // Od prawej.
            buttonsPanel.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            // Nazwa.
            buttonsPanel.Name = "buttonsPanel";
            // Rozmiar.
            buttonsPanel.Size = new System.Drawing.Size(396, 36);
            // Kolejność.
            buttonsPanel.TabIndex = 3;
            //
            // cancelButton: „Anuluj”
            //
            cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            // Nazwa.
            cancelButton.Name = "cancelButton";
            // Rozmiar.
            cancelButton.Size = new System.Drawing.Size(96, 28);
            // Kolejność.
            cancelButton.TabIndex = 1;
            // Napis.
            cancelButton.Text = Ui.LaplacePdfIntroCancel;
            //
            // saveButton: „Zapisz PDF”
            //
            saveButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            // Nazwa.
            saveButton.Name = "saveButton";
            // Rozmiar.
            saveButton.Size = new System.Drawing.Size(110, 28);
            // Kolejność.
            saveButton.TabIndex = 0;
            // Napis.
            saveButton.Text = Ui.LaplacePdfIntroSave;
            //
            // PdfIntroForm: okno wyboru miejsca wstępu w PDF
            //
            AcceptButton = saveButton;
            // Esc zamyka.
            CancelButton = cancelButton;
            // Rozmiar wnętrza.
            ClientSize = new System.Drawing.Size(420, 150);
            // Przyciski.
            Controls.Add(buttonsPanel);
            // „Przy każdym zadaniu” (Dock Top: dodany przed górnymi jest niżej).
            Controls.Add(eachRadioButton);
            // „Raz na początku”.
            Controls.Add(onceRadioButton);
            // Objaśnienie.
            Controls.Add(hintLabel);
            // Ramka okna dialogowego.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            // Bez maksymalizacji.
            MaximizeBox = false;
            // Bez minimalizacji.
            MinimizeBox = false;
            // Nazwa.
            Name = "PdfIntroForm";
            // Margines.
            Padding = new System.Windows.Forms.Padding(12);
            // Bez paska zadań.
            ShowInTaskbar = false;
            // Na środku okna działu.
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            // Tytuł.
            Text = Ui.LaplacePdfIntroTitle;
            // Pasek przycisków.
            buttonsPanel.ResumeLayout(false);
            // Okno.
            ResumeLayout(false);
        }

        #endregion

        // Objaśnienie.
        private System.Windows.Forms.Label hintLabel;
        // „Raz na początku”.
        private System.Windows.Forms.RadioButton onceRadioButton;
        // „Przy każdym zadaniu”.
        private System.Windows.Forms.RadioButton eachRadioButton;
        // Pasek przycisków.
        private System.Windows.Forms.FlowLayoutPanel buttonsPanel;
        // „Zapisz PDF”.
        private System.Windows.Forms.Button saveButton;
        // „Anuluj”.
        private System.Windows.Forms.Button cancelButton;
    }
}
