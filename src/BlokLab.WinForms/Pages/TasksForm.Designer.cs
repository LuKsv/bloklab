namespace BlokLab.WinForms.Pages
{
    partial class TasksForm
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
            tilesPanel = new System.Windows.Forms.FlowLayoutPanel();
            descriptionLabel = new System.Windows.Forms.Label();
            inputLabel = new System.Windows.Forms.Label();
            inputTextBox = new System.Windows.Forms.TextBox();
            buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
            solveButton = new System.Windows.Forms.Button();
            exampleButton = new System.Windows.Forms.Button();
            resultsPanel = new System.Windows.Forms.Panel();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            buttonsPanel.SuspendLayout();
            SuspendLayout();
            //
            // headingLabel: etykieta „Wybierz typ zadania”
            //
            headingLabel.AccessibleName = Ui.TasksHeading;
            headingLabel.Dock = System.Windows.Forms.DockStyle.Top;
            headingLabel.Location = new System.Drawing.Point(0, 0);
            headingLabel.Name = "headingLabel";
            headingLabel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            headingLabel.Size = new System.Drawing.Size(800, 48);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.TasksHeading;
            //
            // leadLabel: etykieta „Stabilność, uchyb ustalony, odpowiedź czasowa i ułamki proste: wpisz…”
            //
            leadLabel.AccessibleName = Ui.TasksLead;
            leadLabel.Dock = System.Windows.Forms.DockStyle.Top;
            leadLabel.Location = new System.Drawing.Point(0, 48);
            leadLabel.Name = "leadLabel";
            leadLabel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            leadLabel.Size = new System.Drawing.Size(800, 40);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.TasksLead;
            //
            // tilesPanel: panel z kafelkami (układa je w rzędach)
            //
            tilesPanel.Dock = System.Windows.Forms.DockStyle.Top;
            tilesPanel.Location = new System.Drawing.Point(0, 88);
            tilesPanel.Name = "tilesPanel";
            tilesPanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 0);
            tilesPanel.Size = new System.Drawing.Size(800, 124);
            tilesPanel.TabIndex = 2;
            //
            // descriptionLabel: etykieta z opisem wybranego zadania
            //
            descriptionLabel.Dock = System.Windows.Forms.DockStyle.Top;
            descriptionLabel.Location = new System.Drawing.Point(0, 212);
            descriptionLabel.Name = "descriptionLabel";
            descriptionLabel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 0);
            descriptionLabel.Size = new System.Drawing.Size(800, 44);
            descriptionLabel.TabIndex = 3;
            //
            // inputLabel: etykieta „Dane zadania”
            //
            inputLabel.AccessibleName = Ui.TasksInputLabel;
            inputLabel.Dock = System.Windows.Forms.DockStyle.Top;
            inputLabel.Location = new System.Drawing.Point(0, 256);
            inputLabel.Name = "inputLabel";
            inputLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            inputLabel.Size = new System.Drawing.Size(800, 28);
            inputLabel.TabIndex = 4;
            inputLabel.Text = Ui.TasksInputLabel;
            //
            // inputTextBox: pole tekstowe „Dane zadania”
            //
            inputTextBox.AcceptsReturn = true;
            inputTextBox.AccessibleName = Ui.TasksInputLabel;
            inputTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            inputTextBox.Location = new System.Drawing.Point(0, 284);
            inputTextBox.Multiline = true;
            inputTextBox.Name = "inputTextBox";
            inputTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            inputTextBox.Size = new System.Drawing.Size(800, 110);
            inputTextBox.TabIndex = 5;
            inputTextBox.WordWrap = false;
            //
            // buttonsPanel: panel układający kontrolki w rzędzie
            //
            // Kontrolki umieszczone w buttonsPanel.
            buttonsPanel.Controls.Add(solveButton);
            buttonsPanel.Controls.Add(exampleButton);
            // Dalsze ustawienia buttonsPanel: położenie, rozmiar, napisy.
            buttonsPanel.Dock = System.Windows.Forms.DockStyle.Top;
            buttonsPanel.Location = new System.Drawing.Point(0, 394);
            buttonsPanel.Name = "buttonsPanel";
            buttonsPanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            buttonsPanel.Size = new System.Drawing.Size(800, 48);
            buttonsPanel.TabIndex = 6;
            //
            // solveButton: przycisk „Rozwiąż”
            //
            solveButton.AccessibleName = Ui.TasksSolve;
            solveButton.Location = new System.Drawing.Point(15, 7);
            solveButton.Name = "solveButton";
            solveButton.Size = new System.Drawing.Size(140, 34);
            solveButton.TabIndex = 0;
            solveButton.Text = Ui.TasksSolve;
            solveButton.UseVisualStyleBackColor = true;
            solveButton.Click += solveButton_Click;
            //
            // exampleButton: przycisk „Wstaw przykład”
            //
            exampleButton.AccessibleName = Ui.TasksExample;
            exampleButton.Location = new System.Drawing.Point(161, 7);
            exampleButton.Name = "exampleButton";
            exampleButton.Size = new System.Drawing.Size(160, 34);
            exampleButton.TabIndex = 1;
            exampleButton.Text = Ui.TasksExample;
            exampleButton.UseVisualStyleBackColor = true;
            exampleButton.Click += exampleButton_Click;
            //
            // resultsPanel: panel „Wybierz typ zadania”
            //
            resultsPanel.AccessibleName = Ui.TasksHeading;
            resultsPanel.AutoScroll = true;
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            resultsPanel.Location = new System.Drawing.Point(0, 442);
            resultsPanel.Name = "resultsPanel";
            resultsPanel.Size = new System.Drawing.Size(800, 258);
            resultsPanel.TabIndex = 7;
            //
            // TasksForm: całe okno, tytuł „Zadania · BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            ClientSize = new System.Drawing.Size(800, 700);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(resultsPanel);
            Controls.Add(buttonsPanel);
            Controls.Add(inputTextBox);
            Controls.Add(inputLabel);
            Controls.Add(descriptionLabel);
            Controls.Add(tilesPanel);
            Controls.Add(leadLabel);
            Controls.Add(headingLabel);
            // Dalsze ustawienia okna.
            MinimumSize = new System.Drawing.Size(560, 520);
            Name = "TasksForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.TasksPageTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            buttonsPanel.ResumeLayout(false);
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.FlowLayoutPanel tilesPanel;
        private System.Windows.Forms.Label descriptionLabel;
        private System.Windows.Forms.Label inputLabel;
        private System.Windows.Forms.TextBox inputTextBox;
        private System.Windows.Forms.FlowLayoutPanel buttonsPanel;
        private System.Windows.Forms.Button solveButton;
        private System.Windows.Forms.Button exampleButton;
        private System.Windows.Forms.Panel resultsPanel;
    }
}
