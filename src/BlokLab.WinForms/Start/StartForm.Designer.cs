namespace BlokLab.WinForms.Start
{
    partial class StartForm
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
            components = new System.ComponentModel.Container();
            headerPanel = new System.Windows.Forms.Panel();
            headingLabel = new System.Windows.Forms.Label();
            leadLabel = new System.Windows.Forms.Label();
            tilesPanel = new System.Windows.Forms.FlowLayoutPanel();
            laplaceCard = new BlokLab.WinForms.Controls.SectionCard();
            blocksCard = new BlokLab.WinForms.Controls.SectionCard();
            electricalCard = new BlokLab.WinForms.Controls.SectionCard();
            mechanicalCard = new BlokLab.WinForms.Controls.SectionCard();
            timeCard = new BlokLab.WinForms.Controls.SectionCard();
            frequencyCard = new BlokLab.WinForms.Controls.SectionCard();
            bottomPanel = new System.Windows.Forms.Panel();
            recentLabel = new System.Windows.Forms.Label();
            recentPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Dalsze kontrolki okna.
            continueButton = new BlokLab.WinForms.Controls.AccentButton();
            rememberCheckBox = new System.Windows.Forms.CheckBox();
            toolTip = new System.Windows.Forms.ToolTip(components);
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            headerPanel.SuspendLayout();
            tilesPanel.SuspendLayout();
            bottomPanel.SuspendLayout();
            SuspendLayout();
            //
            // headerPanel: górny panel z powitaniem
            //
            headerPanel.BackColor = System.Drawing.Color.Transparent;
            // Kontrolki umieszczone w headerPanel.
            headerPanel.Controls.Add(leadLabel);
            headerPanel.Controls.Add(headingLabel);
            // Dalsze ustawienia headerPanel: położenie, rozmiar, napisy.
            headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
            headerPanel.Location = new System.Drawing.Point(0, 0);
            headerPanel.Name = "headerPanel";
            headerPanel.Size = new System.Drawing.Size(900, 100);
            headerPanel.TabIndex = 2;
            //
            // headingLabel: etykieta „Wybierz dział”
            //
            headingLabel.AutoSize = true;
            headingLabel.BackColor = System.Drawing.Color.Transparent;
            headingLabel.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            headingLabel.Location = new System.Drawing.Point(28, 20);
            headingLabel.Name = "headingLabel";
            headingLabel.Size = new System.Drawing.Size(150, 30);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.SectionsHeading;
            //
            // leadLabel: etykieta „BlokLab zbiera narzędzia do automatyki w działach. Wybierz dział, w…”
            //
            leadLabel.BackColor = System.Drawing.Color.Transparent;
            leadLabel.Location = new System.Drawing.Point(30, 58);
            leadLabel.Name = "leadLabel";
            leadLabel.Size = new System.Drawing.Size(780, 34);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.SectionsLead;
            //
            // tilesPanel: panel z kafelkami (układa je w rzędach)
            //
            tilesPanel.AutoScroll = true;
            tilesPanel.BackColor = System.Drawing.Color.Transparent;
            // Kontrolki umieszczone w tilesPanel.
            tilesPanel.Controls.Add(laplaceCard);
            tilesPanel.Controls.Add(electricalCard);
            tilesPanel.Controls.Add(mechanicalCard);
            tilesPanel.Controls.Add(blocksCard);
            tilesPanel.Controls.Add(timeCard);
            tilesPanel.Controls.Add(frequencyCard);
            // Dalsze ustawienia tilesPanel: położenie, rozmiar, napisy.
            tilesPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            tilesPanel.Location = new System.Drawing.Point(0, 100);
            tilesPanel.Name = "tilesPanel";
            tilesPanel.Padding = new System.Windows.Forms.Padding(16, 0, 8, 0);
            tilesPanel.Size = new System.Drawing.Size(900, 500);
            tilesPanel.TabIndex = 0;
            //
            // laplaceCard: kafelek działu Laplace’a
            //
            laplaceCard.Margin = new System.Windows.Forms.Padding(4);
            laplaceCard.Name = "laplaceCard";
            laplaceCard.Number = 1;
            laplaceCard.Size = new System.Drawing.Size(260, 230);
            laplaceCard.TabIndex = 0;
            laplaceCard.SectionChosen += card_SectionChosen;
            //
            // blocksCard: kafelek działu schematów blokowych
            //
            blocksCard.Margin = new System.Windows.Forms.Padding(4);
            blocksCard.Name = "blocksCard";
            blocksCard.Number = 4;
            blocksCard.Size = new System.Drawing.Size(260, 230);
            blocksCard.TabIndex = 3;
            blocksCard.SectionChosen += card_SectionChosen;
            //
            // electricalCard: kafelek działu układów elektrycznych
            //
            electricalCard.Margin = new System.Windows.Forms.Padding(4);
            electricalCard.Name = "electricalCard";
            electricalCard.Number = 2;
            electricalCard.Size = new System.Drawing.Size(260, 230);
            electricalCard.TabIndex = 1;
            electricalCard.SectionChosen += card_SectionChosen;
            //
            // mechanicalCard: kafelek działu układów mechanicznych
            //
            mechanicalCard.Margin = new System.Windows.Forms.Padding(4);
            mechanicalCard.Name = "mechanicalCard";
            mechanicalCard.Number = 3;
            mechanicalCard.Size = new System.Drawing.Size(260, 230);
            mechanicalCard.TabIndex = 2;
            mechanicalCard.SectionChosen += card_SectionChosen;
            //
            // timeCard: kafelek działu odpowiedzi czasowej
            //
            timeCard.Margin = new System.Windows.Forms.Padding(4);
            timeCard.Name = "timeCard";
            timeCard.Number = 5;
            timeCard.Size = new System.Drawing.Size(260, 230);
            timeCard.TabIndex = 4;
            timeCard.SectionChosen += card_SectionChosen;
            //
            // frequencyCard: kafelek działu częstotliwości
            //
            frequencyCard.Margin = new System.Windows.Forms.Padding(4);
            frequencyCard.Name = "frequencyCard";
            frequencyCard.Number = 6;
            frequencyCard.Size = new System.Drawing.Size(260, 230);
            frequencyCard.TabIndex = 5;
            frequencyCard.SectionChosen += card_SectionChosen;
            //
            // bottomPanel: dolny panel z przyciskiem
            //
            bottomPanel.BackColor = System.Drawing.Color.Transparent;
            // Kontrolki umieszczone w bottomPanel.
            bottomPanel.Controls.Add(continueButton);
            bottomPanel.Controls.Add(rememberCheckBox);
            bottomPanel.Controls.Add(recentPanel);
            bottomPanel.Controls.Add(recentLabel);
            // Dalsze ustawienia bottomPanel: położenie, rozmiar, napisy.
            bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            bottomPanel.Location = new System.Drawing.Point(0, 600);
            bottomPanel.Name = "bottomPanel";
            bottomPanel.Size = new System.Drawing.Size(900, 104);
            bottomPanel.TabIndex = 1;
            //
            // recentLabel: etykieta „Ostatnio otwarte”
            //
            recentLabel.AutoSize = true;
            recentLabel.BackColor = System.Drawing.Color.Transparent;
            recentLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            recentLabel.Location = new System.Drawing.Point(28, 14);
            recentLabel.Name = "recentLabel";
            recentLabel.Size = new System.Drawing.Size(110, 17);
            recentLabel.TabIndex = 0;
            recentLabel.Text = Ui.StartRecentHeading;
            //
            // recentPanel: panel z ostatnio otwieranymi plikami
            //
            recentPanel.BackColor = System.Drawing.Color.Transparent;
            recentPanel.Location = new System.Drawing.Point(24, 38);
            recentPanel.Name = "recentPanel";
            recentPanel.Size = new System.Drawing.Size(560, 48);
            recentPanel.TabIndex = 1;
            //
            // rememberCheckBox: pole wyboru „Zawsze otwieraj ten dział”
            //
            rememberCheckBox.AutoSize = true;
            rememberCheckBox.BackColor = System.Drawing.Color.Transparent;
            rememberCheckBox.Location = new System.Drawing.Point(30, 72);
            rememberCheckBox.Name = "rememberCheckBox";
            rememberCheckBox.Size = new System.Drawing.Size(200, 19);
            rememberCheckBox.TabIndex = 3;
            rememberCheckBox.Text = Ui.StartRemember;
            rememberCheckBox.UseVisualStyleBackColor = false;
            //
            // continueButton: przycisk akcentu „Kontynuuj ostatni schemat”
            //
            continueButton.BackColor = System.Drawing.Color.Transparent;
            continueButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            continueButton.Location = new System.Drawing.Point(640, 30);
            continueButton.Name = "continueButton";
            continueButton.Size = new System.Drawing.Size(232, 40);
            continueButton.TabIndex = 2;
            continueButton.Text = Ui.StartContinue;
            continueButton.Click += continueButton_Click;
            //
            // StartForm: całe okno, tytuł „BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(900, 700);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(tilesPanel);
            Controls.Add(bottomPanel);
            Controls.Add(headerPanel);
            // Dalsze ustawienia okna.
            MinimumSize = new System.Drawing.Size(580, 520);
            Name = "StartForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AppName;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            headerPanel.ResumeLayout(false);
            headerPanel.PerformLayout();
            tilesPanel.ResumeLayout(false);
            bottomPanel.ResumeLayout(false);
            bottomPanel.PerformLayout();
            // Na końcu układ całego okna.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Panel headerPanel;
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.FlowLayoutPanel tilesPanel;
        private BlokLab.WinForms.Controls.SectionCard laplaceCard;
        private BlokLab.WinForms.Controls.SectionCard blocksCard;
        private BlokLab.WinForms.Controls.SectionCard electricalCard;
        private BlokLab.WinForms.Controls.SectionCard mechanicalCard;
        private BlokLab.WinForms.Controls.SectionCard timeCard;
        private BlokLab.WinForms.Controls.SectionCard frequencyCard;
        private System.Windows.Forms.Panel bottomPanel;
        private System.Windows.Forms.Label recentLabel;
        private System.Windows.Forms.FlowLayoutPanel recentPanel;
        private BlokLab.WinForms.Controls.AccentButton continueButton;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.CheckBox rememberCheckBox;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
