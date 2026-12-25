namespace BlokLab.WinForms.Start
{
    partial class SplashForm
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
            nameLabel = new System.Windows.Forms.Label();
            versionLabel = new System.Windows.Forms.Label();
            statusLabel = new System.Windows.Forms.Label();
            progressBar = new BlokLab.WinForms.Controls.ThinProgressBar();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // nameLabel: etykieta „BlokLab”
            //
            nameLabel.AccessibleName = Ui.AppName;
            nameLabel.BackColor = System.Drawing.Color.Transparent;
            nameLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 32F, System.Drawing.FontStyle.Bold);
            nameLabel.Location = new System.Drawing.Point(0, 150);
            nameLabel.Name = "nameLabel";
            nameLabel.Size = new System.Drawing.Size(560, 58);
            nameLabel.TabIndex = 0;
            nameLabel.Text = Ui.AppName;
            nameLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // versionLabel: etykieta z numerem wersji
            //
            versionLabel.BackColor = System.Drawing.Color.Transparent;
            versionLabel.Font = new System.Drawing.Font("Segoe UI", 11F);
            versionLabel.Location = new System.Drawing.Point(0, 206);
            versionLabel.Name = "versionLabel";
            versionLabel.Size = new System.Drawing.Size(560, 24);
            versionLabel.TabIndex = 1;
            versionLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // statusLabel: etykieta ze stanem wczytywania
            //
            statusLabel.BackColor = System.Drawing.Color.Transparent;
            statusLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            statusLabel.Location = new System.Drawing.Point(40, 262);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new System.Drawing.Size(480, 22);
            statusLabel.TabIndex = 2;
            statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // progressBar: cienki pasek postępu „Postęp uruchamiania”
            //
            progressBar.AccessibleName = Ui.SplashProgress;
            progressBar.Location = new System.Drawing.Point(40, 290);
            progressBar.Name = "progressBar";
            progressBar.Size = new System.Drawing.Size(480, 4);
            progressBar.TabIndex = 3;
            //
            // SplashForm: całe okno, tytuł „BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(560, 320);
            ControlBox = false;
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(progressBar);
            Controls.Add(statusLabel);
            Controls.Add(versionLabel);
            Controls.Add(nameLabel);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SplashForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AppName;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.Label versionLabel;
        private System.Windows.Forms.Label statusLabel;
        private BlokLab.WinForms.Controls.ThinProgressBar progressBar;
    }
}
