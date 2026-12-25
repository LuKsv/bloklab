namespace BlokLab.WinForms.Diagnostics
{
    partial class ErrorForm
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
            messageLabel = new System.Windows.Forms.Label();
            logLabel = new System.Windows.Forms.Label();
            openFolderButton = new System.Windows.Forms.Button();
            continueButton = new System.Windows.Forms.Button();
            exitButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // headingLabel: etykieta „Coś poszło nie tak”
            //
            headingLabel.AccessibleName = Ui.ErrorHeading;
            headingLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 14F, System.Drawing.FontStyle.Bold);
            headingLabel.Location = new System.Drawing.Point(20, 16);
            headingLabel.Name = "headingLabel";
            headingLabel.Size = new System.Drawing.Size(480, 32);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.ErrorHeading;
            //
            // messageLabel: etykieta z opisem błędu
            //
            messageLabel.Location = new System.Drawing.Point(20, 56);
            messageLabel.Name = "messageLabel";
            messageLabel.Size = new System.Drawing.Size(480, 70);
            messageLabel.TabIndex = 1;
            //
            // logLabel: etykieta z informacją o dzienniku błędów
            //
            logLabel.Location = new System.Drawing.Point(20, 130);
            logLabel.Name = "logLabel";
            logLabel.Size = new System.Drawing.Size(480, 44);
            logLabel.TabIndex = 2;
            //
            // openFolderButton: przycisk „Otwórz folder dziennika”
            //
            openFolderButton.AccessibleName = Ui.ErrorOpenFolder;
            openFolderButton.Location = new System.Drawing.Point(20, 190);
            openFolderButton.Name = "openFolderButton";
            openFolderButton.Size = new System.Drawing.Size(170, 32);
            openFolderButton.TabIndex = 3;
            openFolderButton.Text = Ui.ErrorOpenFolder;
            openFolderButton.UseVisualStyleBackColor = true;
            openFolderButton.Click += openFolderButton_Click;
            //
            // continueButton: przycisk „Pracuj dalej”
            //
            continueButton.AccessibleName = Ui.ErrorContinue;
            continueButton.DialogResult = System.Windows.Forms.DialogResult.Retry;
            continueButton.Location = new System.Drawing.Point(244, 190);
            continueButton.Name = "continueButton";
            continueButton.Size = new System.Drawing.Size(130, 32);
            continueButton.TabIndex = 4;
            continueButton.Text = Ui.ErrorContinue;
            continueButton.UseVisualStyleBackColor = true;
            //
            // exitButton: przycisk „Zamknij program”
            //
            exitButton.AccessibleName = Ui.ErrorExit;
            exitButton.DialogResult = System.Windows.Forms.DialogResult.Abort;
            exitButton.Location = new System.Drawing.Point(380, 190);
            exitButton.Name = "exitButton";
            exitButton.Size = new System.Drawing.Size(120, 32);
            exitButton.TabIndex = 5;
            exitButton.Text = Ui.ErrorExit;
            exitButton.UseVisualStyleBackColor = true;
            //
            // ErrorForm: całe okno, tytuł „Coś poszło nie tak”
            //
            AcceptButton = continueButton;
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = exitButton;
            ClientSize = new System.Drawing.Size(520, 240);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(exitButton);
            Controls.Add(continueButton);
            Controls.Add(openFolderButton);
            Controls.Add(logLabel);
            Controls.Add(messageLabel);
            Controls.Add(headingLabel);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "ErrorForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.ErrorHeading;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label messageLabel;
        private System.Windows.Forms.Label logLabel;
        private System.Windows.Forms.Button openFolderButton;
        private System.Windows.Forms.Button continueButton;
        private System.Windows.Forms.Button exitButton;
    }
}
