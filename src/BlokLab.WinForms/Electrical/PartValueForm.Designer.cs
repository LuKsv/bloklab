// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical
{
    // Część okna tworzona przez projektanta Visual Studio.
    partial class PartValueForm
    {
        #region Windows Form Designer generated code

        /// <summary>Required method for Designer support.</summary>
        // Buduje kontrolki okna.
        private void InitializeComponent()
        {
            // Pytanie.
            promptLabel = new System.Windows.Forms.Label();
            // Pole wartości.
            valueTextBox = new System.Windows.Forms.TextBox();
            // Lista jednostek (ELE-021).
            unitComboBox = new System.Windows.Forms.ComboBox();
            // Podgląd wzoru.
            previewView = new BlokLab.WinForms.Formulas.MathView();
            // Opis błędu.
            errorLabel = new System.Windows.Forms.Label();
            // Pasek przycisków.
            buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Przycisk „Ustaw”.
            okButton = new System.Windows.Forms.Button();
            // Przycisk „Anuluj”.
            cancelButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ.
            buttonsPanel.SuspendLayout();
            // Okno.
            SuspendLayout();
            //
            // promptLabel: pytanie o wartość
            //
            promptLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            promptLabel.Name = "promptLabel";
            // Rozmiar.
            promptLabel.Size = new System.Drawing.Size(396, 44);
            // Kolejność.
            promptLabel.TabIndex = 0;
            //
            // valueTextBox: tekst wartości
            //
            valueTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            valueTextBox.Name = "valueTextBox";
            // Rozmiar.
            valueTextBox.Size = new System.Drawing.Size(396, 23);
            // Kolejność.
            valueTextBox.TabIndex = 1;
            // Zmiana tekstu odświeża podgląd.
            valueTextBox.TextChanged += valueTextBox_TextChanged;
            //
            // unitComboBox: jednostka liczby (Ω, kΩ, MΩ; H, mH, µH; F, µF, nF, pF)
            //
            unitComboBox.Dock = System.Windows.Forms.DockStyle.Top;
            // Tylko wybór z listy.
            unitComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            // Nazwa dla czytnika ekranu.
            unitComboBox.AccessibleName = Ui.ElectricalValueUnit;
            // Nazwa.
            unitComboBox.Name = "unitComboBox";
            // Rozmiar.
            unitComboBox.Size = new System.Drawing.Size(396, 23);
            // Kolejność.
            unitComboBox.TabIndex = 2;
            // Zmiana jednostki odświeża podgląd.
            unitComboBox.SelectedIndexChanged += valueTextBox_TextChanged;
            //
            // previewView: podgląd wzoru
            //
            previewView.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            previewView.Name = "previewView";
            // Rozmiar.
            previewView.Size = new System.Drawing.Size(396, 48);
            // Kolejność.
            previewView.TabIndex = 3;
            //
            // errorLabel: opis błędu
            //
            errorLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            errorLabel.Name = "errorLabel";
            // Rozmiar.
            errorLabel.Size = new System.Drawing.Size(396, 40);
            // Kolejność.
            errorLabel.TabIndex = 4;
            //
            // buttonsPanel: przyciski od prawej
            //
            buttonsPanel.Controls.Add(cancelButton);
            // „Ustaw”.
            buttonsPanel.Controls.Add(okButton);
            // Na dole.
            buttonsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            // Od prawej.
            buttonsPanel.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            // Nazwa.
            buttonsPanel.Name = "buttonsPanel";
            // Rozmiar.
            buttonsPanel.Size = new System.Drawing.Size(396, 36);
            // Kolejność.
            buttonsPanel.TabIndex = 5;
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
            cancelButton.Text = Ui.ElectricalValueCancel;
            //
            // okButton: „Ustaw”
            //
            okButton.Name = "okButton";
            // Rozmiar.
            okButton.Size = new System.Drawing.Size(96, 28);
            // Kolejność.
            okButton.TabIndex = 0;
            // Napis.
            okButton.Text = Ui.ElectricalValueOk;
            // Kliknięcie sprawdza i zamyka.
            okButton.Click += okButton_Click;
            //
            // PartValueForm: okno wartości elementu
            //
            AcceptButton = okButton;
            // Esc zamyka.
            CancelButton = cancelButton;
            // Rozmiar wnętrza.
            ClientSize = new System.Drawing.Size(420, 252);
            // Kontrolki w kolejności dokowania.
            Controls.Add(errorLabel);
            // Podgląd.
            Controls.Add(previewView);
            // Jednostka.
            Controls.Add(unitComboBox);
            // Pole.
            Controls.Add(valueTextBox);
            // Pytanie.
            Controls.Add(promptLabel);
            // Przyciski.
            Controls.Add(buttonsPanel);
            // Stała ramka okna dialogowego.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            // Bez maksymalizacji.
            MaximizeBox = false;
            // Bez minimalizacji.
            MinimizeBox = false;
            // Nazwa.
            Name = "PartValueForm";
            // Margines.
            Padding = new System.Windows.Forms.Padding(12);
            // Bez paska zadań.
            ShowInTaskbar = false;
            // Na środku okna działu.
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            // Tytuł.
            Text = Ui.ElectricalValueTitle;
            // Pasek przycisków.
            buttonsPanel.ResumeLayout(false);
            // Okno.
            ResumeLayout(false);
            // Okno.
            PerformLayout();
        }

        #endregion

        // Pytanie.
        private System.Windows.Forms.Label promptLabel;
        // Pole wartości.
        private System.Windows.Forms.TextBox valueTextBox;
        // Lista jednostek.
        private System.Windows.Forms.ComboBox unitComboBox;
        // Podgląd wzoru.
        private BlokLab.WinForms.Formulas.MathView previewView;
        // Opis błędu.
        private System.Windows.Forms.Label errorLabel;
        // Pasek przycisków.
        private System.Windows.Forms.FlowLayoutPanel buttonsPanel;
        // „Ustaw”.
        private System.Windows.Forms.Button okButton;
        // „Anuluj”.
        private System.Windows.Forms.Button cancelButton;
    }
}
