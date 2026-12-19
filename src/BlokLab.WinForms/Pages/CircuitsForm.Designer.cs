namespace BlokLab.WinForms.Pages
{
    partial class CircuitsForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            headingLabel = new System.Windows.Forms.Label();
            leadLabel = new System.Windows.Forms.Label();
            seriesLabel = new System.Windows.Forms.Label();
            seriesTextBox = new System.Windows.Forms.TextBox();
            seriesButtons = new System.Windows.Forms.FlowLayoutPanel();
            shuntLabel = new System.Windows.Forms.Label();
            shuntTextBox = new System.Windows.Forms.TextBox();
            shuntButtons = new System.Windows.Forms.FlowLayoutPanel();
            valuesLabel = new System.Windows.Forms.Label();
            valuesTextBox = new System.Windows.Forms.TextBox();
            solvePanel = new System.Windows.Forms.FlowLayoutPanel();
            solveButton = new System.Windows.Forms.Button();
            resultsPanel = new System.Windows.Forms.Panel();
            seriesButtons.SuspendLayout();
            shuntButtons.SuspendLayout();
            solvePanel.SuspendLayout();
            SuspendLayout();
            //
            // headingLabel
            //
            headingLabel.AccessibleName = Ui.CircuitsHeading;
            headingLabel.Dock = System.Windows.Forms.DockStyle.Top;
            headingLabel.Location = new System.Drawing.Point(0, 0);
            headingLabel.Name = "headingLabel";
            headingLabel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            headingLabel.Size = new System.Drawing.Size(800, 48);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.CircuitsHeading;
            //
            // leadLabel
            //
            leadLabel.AccessibleName = Ui.CircuitsLead;
            leadLabel.Dock = System.Windows.Forms.DockStyle.Top;
            leadLabel.Location = new System.Drawing.Point(0, 48);
            leadLabel.Name = "leadLabel";
            leadLabel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            leadLabel.Size = new System.Drawing.Size(800, 40);
            leadLabel.TabIndex = 1;
            leadLabel.Text = Ui.CircuitsLead;
            //
            // seriesLabel
            //
            seriesLabel.AccessibleName = Ui.CircuitsSeriesLabel;
            seriesLabel.Dock = System.Windows.Forms.DockStyle.Top;
            seriesLabel.Location = new System.Drawing.Point(0, 88);
            seriesLabel.Name = "seriesLabel";
            seriesLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            seriesLabel.Size = new System.Drawing.Size(800, 28);
            seriesLabel.TabIndex = 2;
            seriesLabel.Text = Ui.CircuitsSeriesLabel;
            //
            // seriesTextBox
            //
            seriesTextBox.AccessibleName = Ui.CircuitsSeriesLabel;
            seriesTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            seriesTextBox.Location = new System.Drawing.Point(0, 116);
            seriesTextBox.Name = "seriesTextBox";
            seriesTextBox.Size = new System.Drawing.Size(800, 27);
            seriesTextBox.TabIndex = 3;
            //
            // seriesButtons
            //
            seriesButtons.Dock = System.Windows.Forms.DockStyle.Top;
            seriesButtons.Location = new System.Drawing.Point(0, 143);
            seriesButtons.Name = "seriesButtons";
            seriesButtons.Padding = new System.Windows.Forms.Padding(0, 2, 0, 2);
            seriesButtons.Size = new System.Drawing.Size(800, 44);
            seriesButtons.TabIndex = 4;
            //
            // shuntLabel
            //
            shuntLabel.AccessibleName = Ui.CircuitsShuntLabel;
            shuntLabel.Dock = System.Windows.Forms.DockStyle.Top;
            shuntLabel.Location = new System.Drawing.Point(0, 187);
            shuntLabel.Name = "shuntLabel";
            shuntLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            shuntLabel.Size = new System.Drawing.Size(800, 28);
            shuntLabel.TabIndex = 5;
            shuntLabel.Text = Ui.CircuitsShuntLabel;
            //
            // shuntTextBox
            //
            shuntTextBox.AccessibleName = Ui.CircuitsShuntLabel;
            shuntTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            shuntTextBox.Location = new System.Drawing.Point(0, 215);
            shuntTextBox.Name = "shuntTextBox";
            shuntTextBox.Size = new System.Drawing.Size(800, 27);
            shuntTextBox.TabIndex = 6;
            //
            // shuntButtons
            //
            shuntButtons.Dock = System.Windows.Forms.DockStyle.Top;
            shuntButtons.Location = new System.Drawing.Point(0, 242);
            shuntButtons.Name = "shuntButtons";
            shuntButtons.Padding = new System.Windows.Forms.Padding(0, 2, 0, 2);
            shuntButtons.Size = new System.Drawing.Size(800, 44);
            shuntButtons.TabIndex = 7;
            //
            // valuesLabel
            //
            valuesLabel.AccessibleName = Ui.CircuitsValuesLabel;
            valuesLabel.Dock = System.Windows.Forms.DockStyle.Top;
            valuesLabel.Location = new System.Drawing.Point(0, 286);
            valuesLabel.Name = "valuesLabel";
            valuesLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            valuesLabel.Size = new System.Drawing.Size(800, 28);
            valuesLabel.TabIndex = 8;
            valuesLabel.Text = Ui.CircuitsValuesLabel;
            //
            // valuesTextBox
            //
            valuesTextBox.AcceptsReturn = true;
            valuesTextBox.AccessibleName = Ui.CircuitsValuesLabel;
            valuesTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            valuesTextBox.Location = new System.Drawing.Point(0, 314);
            valuesTextBox.Multiline = true;
            valuesTextBox.Name = "valuesTextBox";
            valuesTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            valuesTextBox.Size = new System.Drawing.Size(800, 80);
            valuesTextBox.TabIndex = 9;
            //
            // solvePanel
            //
            solvePanel.Controls.Add(solveButton);
            solvePanel.Dock = System.Windows.Forms.DockStyle.Top;
            solvePanel.Location = new System.Drawing.Point(0, 394);
            solvePanel.Name = "solvePanel";
            solvePanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            solvePanel.Size = new System.Drawing.Size(800, 48);
            solvePanel.TabIndex = 10;
            //
            // solveButton
            //
            solveButton.AccessibleName = Ui.CircuitsSolve;
            solveButton.Location = new System.Drawing.Point(15, 7);
            solveButton.Name = "solveButton";
            solveButton.Size = new System.Drawing.Size(140, 34);
            solveButton.TabIndex = 0;
            solveButton.Text = Ui.CircuitsSolve;
            solveButton.UseVisualStyleBackColor = true;
            solveButton.Click += solveButton_Click;
            //
            // resultsPanel
            //
            resultsPanel.AccessibleName = Ui.CircuitsHeading;
            resultsPanel.AutoScroll = true;
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            resultsPanel.Location = new System.Drawing.Point(0, 442);
            resultsPanel.Name = "resultsPanel";
            resultsPanel.Size = new System.Drawing.Size(800, 258);
            resultsPanel.TabIndex = 11;
            //
            // CircuitsForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            ClientSize = new System.Drawing.Size(800, 700);
            Controls.Add(resultsPanel);
            Controls.Add(solvePanel);
            Controls.Add(valuesTextBox);
            Controls.Add(valuesLabel);
            Controls.Add(shuntButtons);
            Controls.Add(shuntTextBox);
            Controls.Add(shuntLabel);
            Controls.Add(seriesButtons);
            Controls.Add(seriesTextBox);
            Controls.Add(seriesLabel);
            Controls.Add(leadLabel);
            Controls.Add(headingLabel);
            MinimumSize = new System.Drawing.Size(600, 600);
            Name = "CircuitsForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.CircuitsPageTitle;
            seriesButtons.ResumeLayout(false);
            shuntButtons.ResumeLayout(false);
            solvePanel.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.Label seriesLabel;
        private System.Windows.Forms.TextBox seriesTextBox;
        private System.Windows.Forms.FlowLayoutPanel seriesButtons;
        private System.Windows.Forms.Label shuntLabel;
        private System.Windows.Forms.TextBox shuntTextBox;
        private System.Windows.Forms.FlowLayoutPanel shuntButtons;
        private System.Windows.Forms.Label valuesLabel;
        private System.Windows.Forms.TextBox valuesTextBox;
        private System.Windows.Forms.FlowLayoutPanel solvePanel;
        private System.Windows.Forms.Button solveButton;
        private System.Windows.Forms.Panel resultsPanel;
    }
}
