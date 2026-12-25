namespace BlokLab.WinForms.Pages
{
    partial class TextForm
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
            headingLabel = new System.Windows.Forms.Label();
            leadLabel = new System.Windows.Forms.Label();
            scriptLabel = new System.Windows.Forms.Label();
            scriptTextBox = new System.Windows.Forms.TextBox();
            solveButton = new System.Windows.Forms.Button();
            resultsPanel = new System.Windows.Forms.Panel();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // headingLabel: etykieta „Rozwiąż schemat z tekstu”
            //
            headingLabel.AccessibleName = Ui.TextHeading;
            headingLabel.Dock = System.Windows.Forms.DockStyle.Top;
            headingLabel.Location = new System.Drawing.Point(0, 0);
            headingLabel.Name = "headingLabel";
            headingLabel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            headingLabel.Size = new System.Drawing.Size(760, 48);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.TextHeading;
            //
            // leadLabel: etykieta „Wklej BlokScript, aby zobaczyć rozwiązanie metodą Masona i metodą…”
            //
            leadLabel.AccessibleName = Ui.TextLead;
            leadLabel.Dock = System.Windows.Forms.DockStyle.Top;
            leadLabel.Location = new System.Drawing.Point(0, 48);
            leadLabel.Name = "leadLabel";
            leadLabel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            leadLabel.Size = new System.Drawing.Size(760, 28);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.TextLead;
            //
            // scriptLabel: etykieta „BlokScript”
            //
            scriptLabel.AccessibleName = Ui.TextScriptLabel;
            scriptLabel.Dock = System.Windows.Forms.DockStyle.Top;
            scriptLabel.Location = new System.Drawing.Point(0, 76);
            scriptLabel.Name = "scriptLabel";
            scriptLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            scriptLabel.Size = new System.Drawing.Size(760, 28);
            scriptLabel.TabIndex = 2;
            scriptLabel.Text = Ui.TextScriptLabel;
            //
            // scriptTextBox: pole tekstowe „BlokScript”
            //
            scriptTextBox.AcceptsReturn = true;
            scriptTextBox.AccessibleName = Ui.TextScriptLabel;
            scriptTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            scriptTextBox.Location = new System.Drawing.Point(0, 104);
            scriptTextBox.Multiline = true;
            scriptTextBox.Name = "scriptTextBox";
            scriptTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            scriptTextBox.Size = new System.Drawing.Size(760, 180);
            scriptTextBox.TabIndex = 3;
            scriptTextBox.WordWrap = false;
            //
            // solveButton: przycisk „Rozwiąż”
            //
            solveButton.AccessibleName = Ui.TextResolve;
            solveButton.Dock = System.Windows.Forms.DockStyle.Top;
            solveButton.Location = new System.Drawing.Point(0, 284);
            solveButton.Name = "solveButton";
            solveButton.Size = new System.Drawing.Size(760, 36);
            solveButton.TabIndex = 4;
            solveButton.Text = Ui.TextResolve;
            solveButton.UseVisualStyleBackColor = true;
            solveButton.Click += solveButton_Click;
            //
            // resultsPanel: panel „Rozwiąż schemat z tekstu”
            //
            resultsPanel.AccessibleName = Ui.TextHeading;
            resultsPanel.AutoScroll = true;
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            resultsPanel.Location = new System.Drawing.Point(0, 320);
            resultsPanel.Name = "resultsPanel";
            resultsPanel.Size = new System.Drawing.Size(760, 280);
            resultsPanel.TabIndex = 5;
            //
            // TextForm: całe okno, tytuł „Tekst · BlokLab”
            //
            AcceptButton = null;
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            ClientSize = new System.Drawing.Size(760, 600);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(resultsPanel);
            Controls.Add(solveButton);
            Controls.Add(scriptTextBox);
            Controls.Add(scriptLabel);
            Controls.Add(leadLabel);
            Controls.Add(headingLabel);
            // Dalsze ustawienia okna.
            MinimumSize = new System.Drawing.Size(480, 420);
            Name = "TextForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.TextPageTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.Label scriptLabel;
        private System.Windows.Forms.TextBox scriptTextBox;
        private System.Windows.Forms.Button solveButton;
        private System.Windows.Forms.Panel resultsPanel;
    }
}
