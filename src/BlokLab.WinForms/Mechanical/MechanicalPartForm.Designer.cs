// Przestrzeń nazw okna działu mechanicznego.
namespace BlokLab.WinForms.Mechanical
{
    // Część okna tworzona przez projektanta Visual Studio.
    partial class MechanicalPartForm
    {
        #region Windows Form Designer generated code

        /// <summary>Required method for Designer support.</summary>
        // Buduje kontrolki okna.
        private void InitializeComponent()
        {
            // Pytanie.
            promptLabel = new System.Windows.Forms.Label();
            // Podpis rodzaju.
            kindLabel = new System.Windows.Forms.Label();
            // Lista rodzajów.
            kindComboBox = new System.Windows.Forms.ComboBox();
            // Podpis pierwszego punktu.
            firstLabel = new System.Windows.Forms.Label();
            // Pierwszy punkt.
            firstComboBox = new System.Windows.Forms.ComboBox();
            // Podpis drugiego punktu.
            secondLabel = new System.Windows.Forms.Label();
            // Drugi punkt.
            secondComboBox = new System.Windows.Forms.ComboBox();
            // Podpis wartości.
            valueLabel = new System.Windows.Forms.Label();
            // Pole wartości.
            valueTextBox = new System.Windows.Forms.TextBox();
            // Opis błędu.
            errorLabel = new System.Windows.Forms.Label();
            // Pasek przycisków.
            buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Przycisk „Ustaw”.
            okButton = new System.Windows.Forms.Button();
            // Przycisk „Anuluj”.
            cancelButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ paska.
            buttonsPanel.SuspendLayout();
            // Wstrzymujemy układ okna.
            SuspendLayout();
            //
            // promptLabel: pytanie
            //
            promptLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            promptLabel.Name = "promptLabel";
            // Rozmiar.
            promptLabel.Size = new System.Drawing.Size(396, 44);
            // Kolejność.
            promptLabel.TabIndex = 0;
            //
            // kindLabel: podpis rodzaju
            //
            kindLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            kindLabel.Name = "kindLabel";
            // Rozmiar.
            kindLabel.Size = new System.Drawing.Size(396, 20);
            // Napis.
            kindLabel.Text = Ui.MechanicalPartKind;
            //
            // kindComboBox: rodzaj wejścia albo wyjścia
            //
            kindComboBox.Dock = System.Windows.Forms.DockStyle.Top;
            // Tylko wybór z listy.
            kindComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            // Nazwa dla czytnika ekranu.
            kindComboBox.AccessibleName = Ui.MechanicalPartKind;
            // Nazwa.
            kindComboBox.Name = "kindComboBox";
            // Rozmiar.
            kindComboBox.Size = new System.Drawing.Size(396, 23);
            // Kolejność.
            kindComboBox.TabIndex = 1;
            // Zmiana rodzaju odświeża pola.
            kindComboBox.SelectedIndexChanged += field_Changed;
            //
            // firstLabel: podpis pierwszego punktu
            //
            firstLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            firstLabel.Name = "firstLabel";
            // Rozmiar.
            firstLabel.Size = new System.Drawing.Size(396, 20);
            //
            // firstComboBox: pierwszy punkt (lista albo wpisana nazwa)
            //
            firstComboBox.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa dla czytnika ekranu.
            firstComboBox.AccessibleName = Ui.MechanicalPartFirst;
            // Nazwa.
            firstComboBox.Name = "firstComboBox";
            // Rozmiar.
            firstComboBox.Size = new System.Drawing.Size(396, 23);
            // Kolejność.
            firstComboBox.TabIndex = 2;
            // Zmiana odświeża komunikat.
            firstComboBox.TextChanged += field_Changed;
            //
            // secondLabel: podpis drugiego punktu
            //
            secondLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            secondLabel.Name = "secondLabel";
            // Rozmiar.
            secondLabel.Size = new System.Drawing.Size(396, 20);
            // Napis.
            secondLabel.Text = Ui.MechanicalPartSecond;
            //
            // secondComboBox: drugi punkt
            //
            secondComboBox.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa dla czytnika ekranu.
            secondComboBox.AccessibleName = Ui.MechanicalPartSecond;
            // Nazwa.
            secondComboBox.Name = "secondComboBox";
            // Rozmiar.
            secondComboBox.Size = new System.Drawing.Size(396, 23);
            // Kolejność.
            secondComboBox.TabIndex = 3;
            // Zmiana odświeża komunikat.
            secondComboBox.TextChanged += field_Changed;
            //
            // valueLabel: podpis wartości z jednostką
            //
            valueLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            valueLabel.Name = "valueLabel";
            // Rozmiar.
            valueLabel.Size = new System.Drawing.Size(396, 20);
            //
            // valueTextBox: wartość
            //
            valueTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            valueTextBox.Name = "valueTextBox";
            // Rozmiar.
            valueTextBox.Size = new System.Drawing.Size(396, 23);
            // Kolejność.
            valueTextBox.TabIndex = 4;
            // Zmiana odświeża komunikat.
            valueTextBox.TextChanged += field_Changed;
            //
            // errorLabel: opis błędu
            //
            errorLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            errorLabel.Name = "errorLabel";
            // Rozmiar.
            errorLabel.Size = new System.Drawing.Size(396, 40);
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
            cancelButton.Text = Ui.MechanicalPartCancel;
            //
            // okButton: „Ustaw”
            //
            okButton.Name = "okButton";
            // Rozmiar.
            okButton.Size = new System.Drawing.Size(96, 28);
            // Kolejność.
            okButton.TabIndex = 0;
            // Napis.
            okButton.Text = Ui.MechanicalPartOk;
            // Kliknięcie sprawdza i zamyka.
            okButton.Click += okButton_Click;
            //
            // MechanicalPartForm: okno elementu układu
            //
            AcceptButton = okButton;
            // Esc zamyka.
            CancelButton = cancelButton;
            // Rozmiar wnętrza.
            ClientSize = new System.Drawing.Size(420, 340);
            // Opis błędu (najniżej z pól).
            Controls.Add(errorLabel);
            // Pole wartości.
            Controls.Add(valueTextBox);
            // Podpis wartości.
            Controls.Add(valueLabel);
            // Drugi punkt.
            Controls.Add(secondComboBox);
            // Podpis drugiego punktu.
            Controls.Add(secondLabel);
            // Pierwszy punkt.
            Controls.Add(firstComboBox);
            // Podpis pierwszego punktu.
            Controls.Add(firstLabel);
            // Rodzaj.
            Controls.Add(kindComboBox);
            // Podpis rodzaju.
            Controls.Add(kindLabel);
            // Pytanie (najwyżej).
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
            Name = "MechanicalPartForm";
            // Margines.
            Padding = new System.Windows.Forms.Padding(12);
            // Bez paska zadań.
            ShowInTaskbar = false;
            // Na środku okna działu.
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            // Tytuł.
            Text = Ui.MechanicalPartTitle;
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
        // Podpis rodzaju.
        private System.Windows.Forms.Label kindLabel;
        // Lista rodzajów.
        private System.Windows.Forms.ComboBox kindComboBox;
        // Podpis pierwszego punktu.
        private System.Windows.Forms.Label firstLabel;
        // Pierwszy punkt.
        private System.Windows.Forms.ComboBox firstComboBox;
        // Podpis drugiego punktu.
        private System.Windows.Forms.Label secondLabel;
        // Drugi punkt.
        private System.Windows.Forms.ComboBox secondComboBox;
        // Podpis wartości.
        private System.Windows.Forms.Label valueLabel;
        // Pole wartości.
        private System.Windows.Forms.TextBox valueTextBox;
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
