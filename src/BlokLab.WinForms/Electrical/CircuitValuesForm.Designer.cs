// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical
{
    // Część okna tworzona przez projektanta Visual Studio.
    partial class CircuitValuesForm
    {
        #region Windows Form Designer generated code

        /// <summary>Required method for Designer support.</summary>
        // Buduje kontrolki okna.
        private void InitializeComponent()
        {
            // Objaśnienie.
            hintLabel = new System.Windows.Forms.Label();
            // Tabela wartości.
            valuesTable = new System.Windows.Forms.TableLayoutPanel();
            // Opis błędu.
            errorLabel = new System.Windows.Forms.Label();
            // Pasek przycisków.
            buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Przycisk „Rozwiąż”.
            solveButton = new System.Windows.Forms.Button();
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
            hintLabel.Size = new System.Drawing.Size(396, 48);
            // Kolejność.
            hintLabel.TabIndex = 0;
            // Napis.
            hintLabel.Text = Ui.ElectricalValuesHint;
            //
            // valuesTable: nazwa elementu i pole wartości w każdym wierszu
            //
            valuesTable.AccessibleName = Ui.ElectricalValuesTitle;
            // Przewijanie przy wielu elementach.
            valuesTable.AutoScroll = true;
            // Dwie kolumny.
            valuesTable.ColumnCount = 3;
            // Kolumna nazw do treści.
            valuesTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            // Kolumna pól na resztę.
            valuesTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            // Trzecia kolumna: jednostka.
            valuesTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            // Wypełnia środek.
            valuesTable.Dock = System.Windows.Forms.DockStyle.Fill;
            // Nazwa.
            valuesTable.Name = "valuesTable";
            // Kolejność.
            valuesTable.TabIndex = 1;
            //
            // errorLabel: opis błędu
            //
            errorLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            // Nazwa.
            errorLabel.Name = "errorLabel";
            // Rozmiar.
            errorLabel.Size = new System.Drawing.Size(396, 40);
            // Kolejność.
            errorLabel.TabIndex = 2;
            //
            // buttonsPanel: przyciski od prawej
            //
            buttonsPanel.Controls.Add(cancelButton);
            // „Rozwiąż”.
            buttonsPanel.Controls.Add(solveButton);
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
            cancelButton.Text = Ui.ElectricalValueCancel;
            //
            // solveButton: „Rozwiąż”
            //
            solveButton.Name = "solveButton";
            // Rozmiar.
            solveButton.Size = new System.Drawing.Size(96, 28);
            // Kolejność.
            solveButton.TabIndex = 0;
            // Napis.
            solveButton.Text = Ui.ElectricalValuesSolve;
            // Kliknięcie sprawdza i zamyka.
            solveButton.Click += solveButton_Click;
            //
            // CircuitValuesForm: okno wartości wszystkich elementów
            //
            AcceptButton = solveButton;
            // Esc zamyka.
            CancelButton = cancelButton;
            // Rozmiar wnętrza.
            ClientSize = new System.Drawing.Size(420, 360);
            // Tabela (wypełnia, więc dodana pierwsza).
            Controls.Add(valuesTable);
            // Błąd.
            Controls.Add(errorLabel);
            // Objaśnienie.
            Controls.Add(hintLabel);
            // Przyciski.
            Controls.Add(buttonsPanel);
            // Ramka okna dialogowego ze zmianą rozmiaru.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.SizableToolWindow;
            // Bez maksymalizacji.
            MaximizeBox = false;
            // Bez minimalizacji.
            MinimizeBox = false;
            // Nazwa.
            Name = "CircuitValuesForm";
            // Margines.
            Padding = new System.Windows.Forms.Padding(12);
            // Bez paska zadań.
            ShowInTaskbar = false;
            // Na środku okna działu.
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            // Tytuł.
            Text = Ui.ElectricalValuesTitle;
            // Pasek przycisków.
            buttonsPanel.ResumeLayout(false);
            // Okno.
            ResumeLayout(false);
        }

        #endregion

        // Objaśnienie.
        private System.Windows.Forms.Label hintLabel;
        // Tabela wartości.
        private System.Windows.Forms.TableLayoutPanel valuesTable;
        // Opis błędu.
        private System.Windows.Forms.Label errorLabel;
        // Pasek przycisków.
        private System.Windows.Forms.FlowLayoutPanel buttonsPanel;
        // „Rozwiąż”.
        private System.Windows.Forms.Button solveButton;
        // „Anuluj”.
        private System.Windows.Forms.Button cancelButton;
    }
}
