namespace BlokLab.WinForms.Diagnostics
{
    partial class ProblemReportForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        // Tworzy kontrolki okna i ustawia ich właściwości (kod w kształcie projektanta Visual Studio).
        private void InitializeComponent()
        {
            // Tworzymy kontrolki okna.
            leadLabel = new System.Windows.Forms.Label();
            descriptionBox = new System.Windows.Forms.TextBox();
            diagramCheckBox = new System.Windows.Forms.CheckBox();
            saveButton = new System.Windows.Forms.Button();
            cancelButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // leadLabel: etykieta „Opisz, co się stało. Plik będzie miał opis, wersję programu i…”
            //
            leadLabel.Location = new System.Drawing.Point(20, 16);
            leadLabel.Name = "leadLabel";
            leadLabel.Size = new System.Drawing.Size(480, 44);
            leadLabel.TabIndex = 0;
            leadLabel.Text = Ui.ReportLead;
            //
            // descriptionBox: pole tekstowe „Opis problemu”
            //
            descriptionBox.AccessibleName = Ui.ReportDescription;
            descriptionBox.Location = new System.Drawing.Point(20, 66);
            descriptionBox.Multiline = true;
            descriptionBox.Name = "descriptionBox";
            descriptionBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            descriptionBox.Size = new System.Drawing.Size(480, 120);
            descriptionBox.TabIndex = 1;
            //
            // diagramCheckBox: pole wyboru „Dołącz schemat”
            //
            diagramCheckBox.AccessibleName = Ui.ReportIncludeDiagram;
            diagramCheckBox.AutoSize = true;
            diagramCheckBox.Location = new System.Drawing.Point(20, 196);
            diagramCheckBox.Name = "diagramCheckBox";
            diagramCheckBox.Size = new System.Drawing.Size(200, 24);
            diagramCheckBox.TabIndex = 2;
            diagramCheckBox.Text = Ui.ReportIncludeDiagram;
            diagramCheckBox.UseVisualStyleBackColor = true;
            //
            // saveButton: przycisk „Zapisz plik…”
            //
            saveButton.AccessibleName = Ui.ReportSave;
            saveButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            saveButton.Location = new System.Drawing.Point(290, 236);
            saveButton.Name = "saveButton";
            saveButton.Size = new System.Drawing.Size(130, 32);
            saveButton.TabIndex = 3;
            saveButton.Text = Ui.ReportSave;
            saveButton.UseVisualStyleBackColor = true;
            //
            // cancelButton: przycisk „Anuluj”
            //
            cancelButton.AccessibleName = Ui.ReportCancel;
            cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            cancelButton.Location = new System.Drawing.Point(426, 236);
            cancelButton.Name = "cancelButton";
            cancelButton.Size = new System.Drawing.Size(74, 32);
            cancelButton.TabIndex = 4;
            cancelButton.Text = Ui.ReportCancel;
            cancelButton.UseVisualStyleBackColor = true;
            //
            // ProblemReportForm: całe okno, tytuł „Zgłoś problem”
            //
            AcceptButton = saveButton;
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = cancelButton;
            ClientSize = new System.Drawing.Size(520, 286);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(cancelButton);
            Controls.Add(saveButton);
            Controls.Add(diagramCheckBox);
            Controls.Add(descriptionBox);
            Controls.Add(leadLabel);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "ProblemReportForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.ReportTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.TextBox descriptionBox;
        private System.Windows.Forms.CheckBox diagramCheckBox;
        private System.Windows.Forms.Button saveButton;
        private System.Windows.Forms.Button cancelButton;
    }
}
