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
            headingLabel = new System.Windows.Forms.Label();
            leadLabel = new System.Windows.Forms.Label();
            tilesPanel = new System.Windows.Forms.TableLayoutPanel();
            blocksButton = new BlokLab.WinForms.Controls.TileButton();
            electricalButton = new BlokLab.WinForms.Controls.TileButton();
            mechanicalButton = new BlokLab.WinForms.Controls.TileButton();
            timeButton = new BlokLab.WinForms.Controls.TileButton();
            frequencyButton = new BlokLab.WinForms.Controls.TileButton();
            toolTip = new System.Windows.Forms.ToolTip(components);
            tilesPanel.SuspendLayout();
            SuspendLayout();
            //
            // headingLabel
            //
            headingLabel.AutoSize = true;
            headingLabel.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            headingLabel.Location = new System.Drawing.Point(24, 20);
            headingLabel.Name = "headingLabel";
            headingLabel.Size = new System.Drawing.Size(150, 30);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.SectionsHeading;
            //
            // leadLabel
            //
            leadLabel.Location = new System.Drawing.Point(26, 62);
            leadLabel.Name = "leadLabel";
            leadLabel.Size = new System.Drawing.Size(508, 40);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.SectionsLead;
            //
            // tilesPanel
            //
            tilesPanel.ColumnCount = 2;
            tilesPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            tilesPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            tilesPanel.Controls.Add(blocksButton, 0, 0);
            tilesPanel.Controls.Add(electricalButton, 1, 0);
            tilesPanel.Controls.Add(mechanicalButton, 0, 1);
            tilesPanel.Controls.Add(timeButton, 1, 1);
            tilesPanel.Controls.Add(frequencyButton, 0, 2);
            tilesPanel.Location = new System.Drawing.Point(24, 112);
            tilesPanel.Name = "tilesPanel";
            tilesPanel.RowCount = 3;
            tilesPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            tilesPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            tilesPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.34F));
            tilesPanel.Size = new System.Drawing.Size(512, 270);
            tilesPanel.TabIndex = 2;
            //
            // blocksButton
            //
            blocksButton.Dock = System.Windows.Forms.DockStyle.Fill;
            blocksButton.Margin = new System.Windows.Forms.Padding(4);
            blocksButton.Name = "blocksButton";
            blocksButton.TabIndex = 0;
            blocksButton.Text = Ui.SectionBlocks;
            blocksButton.UseVisualStyleBackColor = true;
            blocksButton.Click += blocksButton_Click;
            //
            // electricalButton
            //
            electricalButton.Dock = System.Windows.Forms.DockStyle.Fill;
            electricalButton.Margin = new System.Windows.Forms.Padding(4);
            electricalButton.Name = "electricalButton";
            electricalButton.TabIndex = 1;
            electricalButton.Text = Ui.SectionElectrical;
            electricalButton.UseVisualStyleBackColor = true;
            electricalButton.Click += sectionButton_Click;
            //
            // mechanicalButton
            //
            mechanicalButton.Dock = System.Windows.Forms.DockStyle.Fill;
            mechanicalButton.Margin = new System.Windows.Forms.Padding(4);
            mechanicalButton.Name = "mechanicalButton";
            mechanicalButton.TabIndex = 2;
            mechanicalButton.Text = Ui.SectionMechanical;
            mechanicalButton.UseVisualStyleBackColor = true;
            mechanicalButton.Click += sectionButton_Click;
            //
            // timeButton
            //
            timeButton.Dock = System.Windows.Forms.DockStyle.Fill;
            timeButton.Margin = new System.Windows.Forms.Padding(4);
            timeButton.Name = "timeButton";
            timeButton.TabIndex = 3;
            timeButton.Text = Ui.SectionTime;
            timeButton.UseVisualStyleBackColor = true;
            timeButton.Click += sectionButton_Click;
            //
            // frequencyButton
            //
            frequencyButton.Dock = System.Windows.Forms.DockStyle.Fill;
            frequencyButton.Margin = new System.Windows.Forms.Padding(4);
            frequencyButton.Name = "frequencyButton";
            frequencyButton.TabIndex = 4;
            frequencyButton.Text = Ui.SectionFrequency;
            frequencyButton.UseVisualStyleBackColor = true;
            frequencyButton.Click += sectionButton_Click;
            //
            // StartForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(560, 410);
            Controls.Add(tilesPanel);
            Controls.Add(leadLabel);
            Controls.Add(headingLabel);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "StartForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AppName;
            tilesPanel.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.TableLayoutPanel tilesPanel;
        private BlokLab.WinForms.Controls.TileButton blocksButton;
        private BlokLab.WinForms.Controls.TileButton electricalButton;
        private BlokLab.WinForms.Controls.TileButton mechanicalButton;
        private BlokLab.WinForms.Controls.TileButton timeButton;
        private BlokLab.WinForms.Controls.TileButton frequencyButton;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
