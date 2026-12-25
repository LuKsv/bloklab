namespace BlokLab.WinForms.Pages
{
    partial class PracticeForm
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
            topPanel = new System.Windows.Forms.FlowLayoutPanel();
            levelLabel = new System.Windows.Forms.Label();
            levelComboBox = new System.Windows.Forms.ComboBox();
            newButton = new System.Windows.Forms.Button();
            worksheetButton = new System.Windows.Forms.Button();
            scoreLabel = new System.Windows.Forms.Label();
            picturePanel = new System.Windows.Forms.Panel();
            emptyLabel = new System.Windows.Forms.Label();
            answerLabel = new System.Windows.Forms.Label();
            answerTextBox = new System.Windows.Forms.TextBox();
            buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
            checkButton = new System.Windows.Forms.Button();
            // Dalsze kontrolki okna.
            keyButton = new System.Windows.Forms.Button();
            verdictLabel = new System.Windows.Forms.Label();
            resultsPanel = new System.Windows.Forms.Panel();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            topPanel.SuspendLayout();
            picturePanel.SuspendLayout();
            buttonsPanel.SuspendLayout();
            SuspendLayout();
            //
            // headingLabel: etykieta „Ćwiczenia ze schematów blokowych”
            //
            headingLabel.AccessibleName = Ui.PracticeHeading;
            headingLabel.Dock = System.Windows.Forms.DockStyle.Top;
            headingLabel.Location = new System.Drawing.Point(0, 0);
            headingLabel.Name = "headingLabel";
            headingLabel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            headingLabel.Size = new System.Drawing.Size(800, 48);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.PracticeHeading;
            //
            // leadLabel: etykieta „Wylosuj zadanie, znajdź transmitancję od wejścia U do wyjścia Y i…”
            //
            leadLabel.AccessibleName = Ui.PracticeLead;
            leadLabel.Dock = System.Windows.Forms.DockStyle.Top;
            leadLabel.Location = new System.Drawing.Point(0, 48);
            leadLabel.Name = "leadLabel";
            leadLabel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            leadLabel.Size = new System.Drawing.Size(800, 40);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.PracticeLead;
            //
            // topPanel: górny rząd: poziom i przyciski
            //
            // Kontrolki umieszczone w topPanel.
            topPanel.Controls.Add(levelLabel);
            topPanel.Controls.Add(levelComboBox);
            topPanel.Controls.Add(newButton);
            topPanel.Controls.Add(worksheetButton);
            topPanel.Controls.Add(scoreLabel);
            // Dalsze ustawienia topPanel: położenie, rozmiar, napisy.
            topPanel.Dock = System.Windows.Forms.DockStyle.Top;
            topPanel.Location = new System.Drawing.Point(0, 88);
            topPanel.Name = "topPanel";
            topPanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            topPanel.Size = new System.Drawing.Size(800, 48);
            topPanel.TabIndex = 2;
            //
            // levelLabel: etykieta „Poziom:”
            //
            levelLabel.Location = new System.Drawing.Point(15, 7);
            levelLabel.Name = "levelLabel";
            levelLabel.Size = new System.Drawing.Size(50, 28);
            levelLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            levelLabel.TabIndex = 0;
            levelLabel.Text = Ui.PracticeLevelLabel;
            //
            // levelComboBox: lista rozwijana „Poziom:”
            //
            levelComboBox.AccessibleName = Ui.PracticeLevelLabel;
            levelComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            levelComboBox.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            levelComboBox.Items.AddRange(new object[] { Ui.PracticeLevelEasy, Ui.PracticeLevelMedium, Ui.PracticeLevelHard });
            levelComboBox.Location = new System.Drawing.Point(71, 7);
            levelComboBox.Name = "levelComboBox";
            levelComboBox.Size = new System.Drawing.Size(200, 28);
            levelComboBox.TabIndex = 1;
            //
            // newButton: przycisk „Nowe zadanie”
            //
            newButton.AccessibleName = Ui.PracticeNew;
            newButton.Location = new System.Drawing.Point(277, 7);
            newButton.Name = "newButton";
            newButton.Size = new System.Drawing.Size(150, 34);
            newButton.TabIndex = 2;
            newButton.Text = Ui.PracticeNew;
            newButton.UseVisualStyleBackColor = true;
            newButton.Click += newButton_Click;
            //
            // worksheetButton: przycisk „Arkusz do druku…”
            //
            worksheetButton.AccessibleDescription = Ui.PracticeWorksheetHint;
            worksheetButton.AccessibleName = Ui.PracticeWorksheet;
            worksheetButton.AutoSize = true;
            worksheetButton.Location = new System.Drawing.Point(433, 7);
            worksheetButton.MinimumSize = new System.Drawing.Size(150, 34);
            worksheetButton.Name = "worksheetButton";
            worksheetButton.Size = new System.Drawing.Size(150, 34);
            worksheetButton.TabIndex = 3;
            worksheetButton.Text = Ui.PracticeWorksheet;
            worksheetButton.UseVisualStyleBackColor = true;
            worksheetButton.Click += worksheetButton_Click;
            //
            // scoreLabel: etykieta „Poprawne: {0} z {1}”
            //
            scoreLabel.AccessibleName = Ui.PracticeScore;
            scoreLabel.AutoSize = true;
            scoreLabel.Location = new System.Drawing.Point(433, 14);
            scoreLabel.Margin = new System.Windows.Forms.Padding(12, 10, 3, 0);
            scoreLabel.Name = "scoreLabel";
            scoreLabel.Size = new System.Drawing.Size(120, 20);
            scoreLabel.TabIndex = 4;
            //
            // picturePanel: panel „Schemat zadania”
            //
            picturePanel.AccessibleName = Ui.PracticePictureLabel;
            // Kontrolki umieszczone w picturePanel.
            picturePanel.Controls.Add(emptyLabel);
            // Dalsze ustawienia picturePanel: położenie, rozmiar, napisy.
            picturePanel.Dock = System.Windows.Forms.DockStyle.Top;
            picturePanel.Location = new System.Drawing.Point(0, 136);
            picturePanel.Name = "picturePanel";
            picturePanel.Size = new System.Drawing.Size(800, 230);
            picturePanel.TabIndex = 3;
            //
            // emptyLabel: etykieta „Wybierz poziom i naciśnij „Nowe zadanie”.”
            //
            emptyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            emptyLabel.Location = new System.Drawing.Point(0, 0);
            emptyLabel.Name = "emptyLabel";
            emptyLabel.Size = new System.Drawing.Size(776, 230);
            emptyLabel.TabIndex = 0;
            emptyLabel.Text = Ui.PracticeEmpty;
            emptyLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // answerLabel: etykieta „Twoja odpowiedź: Y/U =”
            //
            answerLabel.AccessibleName = Ui.PracticeAnswerLabel;
            answerLabel.Dock = System.Windows.Forms.DockStyle.Top;
            answerLabel.Location = new System.Drawing.Point(0, 366);
            answerLabel.Name = "answerLabel";
            answerLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            answerLabel.Size = new System.Drawing.Size(800, 28);
            answerLabel.TabIndex = 4;
            answerLabel.Text = Ui.PracticeAnswerLabel;
            //
            // answerTextBox: pole tekstowe „Twoja odpowiedź: Y/U =”
            //
            answerTextBox.AccessibleName = Ui.PracticeAnswerLabel;
            answerTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            answerTextBox.Location = new System.Drawing.Point(0, 394);
            answerTextBox.Name = "answerTextBox";
            answerTextBox.Size = new System.Drawing.Size(800, 27);
            answerTextBox.TabIndex = 5;
            //
            // buttonsPanel: panel układający kontrolki w rzędzie
            //
            // Kontrolki umieszczone w buttonsPanel.
            buttonsPanel.Controls.Add(checkButton);
            buttonsPanel.Controls.Add(keyButton);
            // Dalsze ustawienia buttonsPanel: położenie, rozmiar, napisy.
            buttonsPanel.Dock = System.Windows.Forms.DockStyle.Top;
            buttonsPanel.Location = new System.Drawing.Point(0, 421);
            buttonsPanel.Name = "buttonsPanel";
            buttonsPanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            buttonsPanel.Size = new System.Drawing.Size(800, 48);
            buttonsPanel.TabIndex = 6;
            //
            // checkButton: przycisk „Sprawdź”
            //
            checkButton.AccessibleName = Ui.PracticeCheck;
            checkButton.Location = new System.Drawing.Point(15, 7);
            checkButton.Name = "checkButton";
            checkButton.Size = new System.Drawing.Size(140, 34);
            checkButton.TabIndex = 0;
            checkButton.Text = Ui.PracticeCheck;
            checkButton.UseVisualStyleBackColor = true;
            checkButton.Click += checkButton_Click;
            //
            // keyButton: przycisk „Pokaż klucz”
            //
            keyButton.AccessibleName = Ui.PracticeShowKey;
            keyButton.Location = new System.Drawing.Point(161, 7);
            keyButton.Name = "keyButton";
            keyButton.Size = new System.Drawing.Size(160, 34);
            keyButton.TabIndex = 1;
            keyButton.Text = Ui.PracticeShowKey;
            keyButton.UseVisualStyleBackColor = true;
            keyButton.Click += keyButton_Click;
            //
            // verdictLabel: etykieta z oceną odpowiedzi
            //
            verdictLabel.AccessibleRole = System.Windows.Forms.AccessibleRole.Alert;
            verdictLabel.Dock = System.Windows.Forms.DockStyle.Top;
            verdictLabel.Location = new System.Drawing.Point(0, 469);
            verdictLabel.Name = "verdictLabel";
            verdictLabel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            verdictLabel.Size = new System.Drawing.Size(800, 44);
            verdictLabel.TabIndex = 7;
            //
            // resultsPanel: panel „Klucz: rozwiązanie krok po kroku”
            //
            resultsPanel.AccessibleName = Ui.PracticeKeyTitle;
            resultsPanel.AutoScroll = true;
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            resultsPanel.Location = new System.Drawing.Point(0, 513);
            resultsPanel.Name = "resultsPanel";
            resultsPanel.Size = new System.Drawing.Size(800, 187);
            resultsPanel.TabIndex = 8;
            //
            // PracticeForm: całe okno, tytuł „Ćwiczenia · BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            ClientSize = new System.Drawing.Size(800, 700);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(resultsPanel);
            Controls.Add(verdictLabel);
            Controls.Add(buttonsPanel);
            Controls.Add(answerTextBox);
            Controls.Add(answerLabel);
            Controls.Add(picturePanel);
            Controls.Add(topPanel);
            Controls.Add(leadLabel);
            Controls.Add(headingLabel);
            // Dalsze ustawienia okna.
            MinimumSize = new System.Drawing.Size(560, 560);
            Name = "PracticeForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.PracticePageTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            topPanel.ResumeLayout(false);
            topPanel.PerformLayout();
            picturePanel.ResumeLayout(false);
            buttonsPanel.ResumeLayout(false);
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.FlowLayoutPanel topPanel;
        private System.Windows.Forms.Label levelLabel;
        private System.Windows.Forms.Label emptyLabel;
        private System.Windows.Forms.ComboBox levelComboBox;
        private System.Windows.Forms.Button newButton;
        private System.Windows.Forms.Button worksheetButton;
        private System.Windows.Forms.Label scoreLabel;
        private System.Windows.Forms.Panel picturePanel;
        private System.Windows.Forms.Label answerLabel;
        private System.Windows.Forms.TextBox answerTextBox;
        private System.Windows.Forms.FlowLayoutPanel buttonsPanel;
        private System.Windows.Forms.Button checkButton;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Button keyButton;
        private System.Windows.Forms.Label verdictLabel;
        private System.Windows.Forms.Panel resultsPanel;
    }
}
