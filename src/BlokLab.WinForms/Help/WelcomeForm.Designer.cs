namespace BlokLab.WinForms.Help
{
    partial class WelcomeForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        // Pojemnik komponentów okna (np. podpowiedzi); zwalniany razem z oknem.
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        // Zwalnianie zasobów: najpierw komponenty okna, potem metoda bazowa.
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        // Tworzy kontrolki okna i ustawia ich właściwości (kod w kształcie projektanta Visual Studio).
        private void InitializeComponent()
        {
            // Tworzymy kontrolki okna.
            titleLabel = new System.Windows.Forms.Label();
            textLabel = new System.Windows.Forms.Label();
            stepLabel = new System.Windows.Forms.Label();
            backButton = new System.Windows.Forms.Button();
            nextButton = new System.Windows.Forms.Button();
            skipButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // titleLabel: etykieta z tytułem slajdu
            //
            titleLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 14F, System.Drawing.FontStyle.Bold);
            titleLabel.Location = new System.Drawing.Point(32, 216);
            titleLabel.Name = "titleLabel";
            titleLabel.Size = new System.Drawing.Size(456, 32);
            titleLabel.TabIndex = 0;
            titleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // textLabel: etykieta z treścią slajdu
            //
            textLabel.Font = new System.Drawing.Font("Segoe UI", 10F);
            textLabel.Location = new System.Drawing.Point(48, 256);
            textLabel.Name = "textLabel";
            textLabel.Size = new System.Drawing.Size(424, 64);
            textLabel.TabIndex = 1;
            textLabel.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            //
            // stepLabel: etykieta z numerem slajdu
            //
            stepLabel.Location = new System.Drawing.Point(32, 328);
            stepLabel.Name = "stepLabel";
            stepLabel.Size = new System.Drawing.Size(456, 20);
            stepLabel.TabIndex = 2;
            stepLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // skipButton: przycisk „Pomiń”
            //
            skipButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            skipButton.Location = new System.Drawing.Point(32, 364);
            skipButton.Name = "skipButton";
            skipButton.Size = new System.Drawing.Size(96, 32);
            skipButton.TabIndex = 5;
            skipButton.Text = Ui.WelcomeSkip;
            skipButton.UseVisualStyleBackColor = true;
            //
            // backButton: przycisk „Wstecz”
            //
            backButton.Location = new System.Drawing.Point(280, 364);
            backButton.Name = "backButton";
            backButton.Size = new System.Drawing.Size(96, 32);
            backButton.TabIndex = 4;
            backButton.Text = Ui.WelcomeBack;
            backButton.UseVisualStyleBackColor = true;
            backButton.Click += backButton_Click;
            //
            // nextButton: przycisk „Dalej”
            //
            nextButton.Location = new System.Drawing.Point(392, 364);
            nextButton.Name = "nextButton";
            nextButton.Size = new System.Drawing.Size(96, 32);
            nextButton.TabIndex = 3;
            nextButton.Text = Ui.WelcomeNext;
            nextButton.UseVisualStyleBackColor = true;
            nextButton.Click += nextButton_Click;
            //
            // WelcomeForm: całe okno, tytuł „Witaj w BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = skipButton;
            ClientSize = new System.Drawing.Size(520, 420);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(nextButton);
            Controls.Add(backButton);
            Controls.Add(skipButton);
            Controls.Add(stepLabel);
            Controls.Add(textLabel);
            Controls.Add(titleLabel);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "WelcomeForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.WelcomeWindowTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label titleLabel;
        private System.Windows.Forms.Label textLabel;
        private System.Windows.Forms.Label stepLabel;
        private System.Windows.Forms.Button backButton;
        private System.Windows.Forms.Button nextButton;
        private System.Windows.Forms.Button skipButton;
    }
}
