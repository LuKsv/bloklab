namespace BlokLab.WinForms.Start
{
    partial class StartForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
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
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            headerPanel = new System.Windows.Forms.Panel();
            headingLabel = new System.Windows.Forms.Label();
            leadLabel = new System.Windows.Forms.Label();
            tilesPanel = new System.Windows.Forms.FlowLayoutPanel();
            blocksCard = new BlokLab.WinForms.Controls.SectionCard();
            electricalCard = new BlokLab.WinForms.Controls.SectionCard();
            mechanicalCard = new BlokLab.WinForms.Controls.SectionCard();
            timeCard = new BlokLab.WinForms.Controls.SectionCard();
            frequencyCard = new BlokLab.WinForms.Controls.SectionCard();
            shortcutsPanel = new System.Windows.Forms.FlowLayoutPanel();
            bottomPanel = new System.Windows.Forms.Panel();
            recentLabel = new System.Windows.Forms.Label();
            recentPanel = new System.Windows.Forms.FlowLayoutPanel();
            continueButton = new BlokLab.WinForms.Controls.AccentButton();
            rememberCheckBox = new System.Windows.Forms.CheckBox();
            toolTip = new System.Windows.Forms.ToolTip(components);
            headerPanel.SuspendLayout();
            tilesPanel.SuspendLayout();
            bottomPanel.SuspendLayout();
            SuspendLayout();
            //
            // headerPanel
            //
            headerPanel.BackColor = System.Drawing.Color.Transparent;
            headerPanel.Controls.Add(leadLabel);
            headerPanel.Controls.Add(headingLabel);
            headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
            headerPanel.Location = new System.Drawing.Point(0, 0);
            headerPanel.Name = "headerPanel";
            headerPanel.Size = new System.Drawing.Size(900, 100);
            headerPanel.TabIndex = 2;
            //
            // headingLabel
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
            // leadLabel
            //
            leadLabel.BackColor = System.Drawing.Color.Transparent;
            leadLabel.Location = new System.Drawing.Point(30, 58);
            leadLabel.Name = "leadLabel";
            leadLabel.Size = new System.Drawing.Size(780, 34);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.SectionsLead;
            //
            // tilesPanel
            //
            tilesPanel.AutoScroll = true;
            tilesPanel.BackColor = System.Drawing.Color.Transparent;
            tilesPanel.Controls.Add(blocksCard);
            tilesPanel.Controls.Add(electricalCard);
            tilesPanel.Controls.Add(mechanicalCard);
            tilesPanel.Controls.Add(timeCard);
            tilesPanel.Controls.Add(frequencyCard);
            tilesPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            tilesPanel.Location = new System.Drawing.Point(0, 100);
            tilesPanel.Name = "tilesPanel";
            tilesPanel.Padding = new System.Windows.Forms.Padding(16, 0, 8, 0);
            tilesPanel.Size = new System.Drawing.Size(900, 500);
            tilesPanel.TabIndex = 0;
            //
            // blocksCard
            //
            blocksCard.Margin = new System.Windows.Forms.Padding(4);
            blocksCard.Name = "blocksCard";
            blocksCard.Number = 1;
            blocksCard.Size = new System.Drawing.Size(260, 230);
            blocksCard.TabIndex = 0;
            blocksCard.SectionChosen += card_SectionChosen;
            //
            // electricalCard
            //
            electricalCard.Margin = new System.Windows.Forms.Padding(4);
            electricalCard.Name = "electricalCard";
            electricalCard.Number = 2;
            electricalCard.Size = new System.Drawing.Size(260, 230);
            electricalCard.TabIndex = 1;
            electricalCard.SectionChosen += card_SectionChosen;
            //
            // mechanicalCard
            //
            mechanicalCard.Margin = new System.Windows.Forms.Padding(4);
            mechanicalCard.Name = "mechanicalCard";
            mechanicalCard.Number = 3;
            mechanicalCard.Size = new System.Drawing.Size(260, 230);
            mechanicalCard.TabIndex = 2;
            mechanicalCard.SectionChosen += card_SectionChosen;
            //
            // timeCard
            //
            timeCard.Margin = new System.Windows.Forms.Padding(4);
            timeCard.Name = "timeCard";
            timeCard.Number = 4;
            timeCard.Size = new System.Drawing.Size(260, 230);
            timeCard.TabIndex = 3;
            timeCard.SectionChosen += card_SectionChosen;
            //
            // frequencyCard
            //
            frequencyCard.Margin = new System.Windows.Forms.Padding(4);
            frequencyCard.Name = "frequencyCard";
            frequencyCard.Number = 5;
            frequencyCard.Size = new System.Drawing.Size(260, 230);
            frequencyCard.TabIndex = 4;
            frequencyCard.SectionChosen += card_SectionChosen;
            //
            // shortcutsPanel
            //
            shortcutsPanel.BackColor = System.Drawing.Color.Transparent;
            shortcutsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            shortcutsPanel.Location = new System.Drawing.Point(0, 548);
            shortcutsPanel.Name = "shortcutsPanel";
            shortcutsPanel.Padding = new System.Windows.Forms.Padding(24, 6, 0, 0);
            shortcutsPanel.Size = new System.Drawing.Size(900, 48);
            shortcutsPanel.TabIndex = 3;
            //
            // bottomPanel
            //
            bottomPanel.BackColor = System.Drawing.Color.Transparent;
            bottomPanel.Controls.Add(continueButton);
            bottomPanel.Controls.Add(rememberCheckBox);
            bottomPanel.Controls.Add(recentPanel);
            bottomPanel.Controls.Add(recentLabel);
            bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            bottomPanel.Location = new System.Drawing.Point(0, 600);
            bottomPanel.Name = "bottomPanel";
            bottomPanel.Size = new System.Drawing.Size(900, 104);
            bottomPanel.TabIndex = 1;
            //
            // recentLabel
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
            // recentPanel
            //
            recentPanel.BackColor = System.Drawing.Color.Transparent;
            recentPanel.Location = new System.Drawing.Point(24, 38);
            recentPanel.Name = "recentPanel";
            recentPanel.Size = new System.Drawing.Size(560, 48);
            recentPanel.TabIndex = 1;
            //
            // rememberCheckBox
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
            // continueButton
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
            // StartForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(900, 700);
            Controls.Add(tilesPanel);
            Controls.Add(shortcutsPanel);
            Controls.Add(bottomPanel);
            Controls.Add(headerPanel);
            MinimumSize = new System.Drawing.Size(580, 520);
            Name = "StartForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AppName;
            headerPanel.ResumeLayout(false);
            headerPanel.PerformLayout();
            tilesPanel.ResumeLayout(false);
            bottomPanel.ResumeLayout(false);
            bottomPanel.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel headerPanel;
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.FlowLayoutPanel tilesPanel;
        private BlokLab.WinForms.Controls.SectionCard blocksCard;
        private BlokLab.WinForms.Controls.SectionCard electricalCard;
        private BlokLab.WinForms.Controls.SectionCard mechanicalCard;
        private BlokLab.WinForms.Controls.SectionCard timeCard;
        private BlokLab.WinForms.Controls.SectionCard frequencyCard;
        private System.Windows.Forms.FlowLayoutPanel shortcutsPanel;
        private System.Windows.Forms.Panel bottomPanel;
        private System.Windows.Forms.Label recentLabel;
        private System.Windows.Forms.FlowLayoutPanel recentPanel;
        private BlokLab.WinForms.Controls.AccentButton continueButton;
        private System.Windows.Forms.CheckBox rememberCheckBox;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
