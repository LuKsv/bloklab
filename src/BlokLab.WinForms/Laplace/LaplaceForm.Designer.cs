namespace BlokLab.WinForms.Laplace
{
    partial class LaplaceForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            fileMenu = new System.Windows.Forms.ToolStripMenuItem();
            changeSectionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editMenu = new System.Windows.Forms.ToolStripMenuItem();
            clearMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            taskMenu = new System.Windows.Forms.ToolStripMenuItem();
            solveMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            aboutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            solveButton = new System.Windows.Forms.ToolStripButton();
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            examplesLabel = new System.Windows.Forms.Label();
            examplesHintLabel = new System.Windows.Forms.Label();
            example3Button = new System.Windows.Forms.Button();
            example4Button = new System.Windows.Forms.Button();
            example5Button = new System.Windows.Forms.Button();
            example6Button = new System.Windows.Forms.Button();
            exampleForcedButton = new System.Windows.Forms.Button();
            exampleThirdButton = new System.Windows.Forms.Button();
            equationLabel = new System.Windows.Forms.Label();
            equationTextBox = new System.Windows.Forms.TextBox();
            syntaxLabel = new System.Windows.Forms.Label();
            previewLabel = new System.Windows.Forms.Label();
            previewView = new BlokLab.WinForms.Formulas.MathView();
            problemLabel = new System.Windows.Forms.Label();
            conditionsLabel = new System.Windows.Forms.Label();
            conditionsPanel = new System.Windows.Forms.FlowLayoutPanel();
            conditionsEmptyLabel = new System.Windows.Forms.Label();
            solveActionButton = new System.Windows.Forms.Button();
            solutionLabel = new System.Windows.Forms.Label();
            resultsPanel = new System.Windows.Forms.Panel();
            solutionEmptyLabel = new System.Windows.Forms.Label();
            menuStrip.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            palettePanel.SuspendLayout();
            canvasArea.SuspendLayout();
            conditionsPanel.SuspendLayout();
            resultsPanel.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip
            //
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, taskMenu, helpMenu });
            //
            // fileMenu
            //
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { changeSectionMenuItem, exitMenuItem });
            fileMenu.Name = "fileMenu";
            fileMenu.Text = Ui.MenuFile;
            //
            // changeSectionMenuItem
            //
            changeSectionMenuItem.Name = "changeSectionMenuItem";
            changeSectionMenuItem.Text = Ui.MenuChangeSection;
            changeSectionMenuItem.Click += changeSectionMenuItem_Click;
            //
            // exitMenuItem
            //
            exitMenuItem.Name = "exitMenuItem";
            exitMenuItem.Text = Ui.MenuExit;
            exitMenuItem.Click += exitMenuItem_Click;
            //
            // editMenu
            //
            editMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { clearMenuItem });
            editMenu.Name = "editMenu";
            editMenu.Text = Ui.MenuEdit;
            //
            // clearMenuItem
            //
            clearMenuItem.Name = "clearMenuItem";
            clearMenuItem.Text = Ui.LaplaceMenuClear;
            clearMenuItem.Click += clearMenuItem_Click;
            //
            // taskMenu
            //
            taskMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { solveMenuItem });
            taskMenu.Name = "taskMenu";
            taskMenu.Text = Ui.LaplaceMenuTask;
            //
            // solveMenuItem
            //
            solveMenuItem.Name = "solveMenuItem";
            solveMenuItem.ShortcutKeyDisplayString = "Enter";
            solveMenuItem.Text = Ui.LaplaceSolve;
            solveMenuItem.Click += solve_Click;
            //
            // helpMenu
            //
            helpMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { aboutMenuItem });
            helpMenu.Name = "helpMenu";
            helpMenu.Text = Ui.MenuHelpWindows;
            //
            // aboutMenuItem
            //
            aboutMenuItem.Name = "aboutMenuItem";
            aboutMenuItem.Text = Ui.LaplaceMenuAbout;
            aboutMenuItem.Click += aboutMenuItem_Click;
            //
            // toolStrip
            //
            toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { solveButton });
            //
            // solveButton
            //
            solveButton.AccessibleName = Ui.LaplaceSolve;
            solveButton.Name = "solveButton";
            solveButton.Text = Ui.LaplaceSolve;
            solveButton.ToolTipText = Ui.LaplaceSolveButton;
            solveButton.Click += solve_Click;
            //
            // statusStrip
            //
            statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { statusLabel });
            //
            // statusLabel
            //
            statusLabel.Name = "statusLabel";
            statusLabel.Text = Ui.LaplaceStatusReady;
            //
            // palettePanel
            //
            palettePanel.Controls.Add(examplesLabel);
            palettePanel.Controls.Add(examplesHintLabel);
            palettePanel.Controls.Add(example3Button);
            palettePanel.Controls.Add(example4Button);
            palettePanel.Controls.Add(example5Button);
            palettePanel.Controls.Add(example6Button);
            palettePanel.Controls.Add(exampleForcedButton);
            palettePanel.Controls.Add(exampleThirdButton);
            palettePanel.Padding = new System.Windows.Forms.Padding(6);
            //
            // examplesLabel
            //
            examplesLabel.AccessibleName = Ui.LaplaceExamplesLabel;
            examplesLabel.AutoSize = true;
            examplesLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            examplesLabel.Margin = new System.Windows.Forms.Padding(4, 6, 4, 2);
            examplesLabel.Name = "examplesLabel";
            examplesLabel.TabIndex = 0;
            examplesLabel.Text = Ui.LaplaceExamplesLabel;
            //
            // examplesHintLabel
            //
            examplesHintLabel.AccessibleName = Ui.LaplaceExamplesHint;
            examplesHintLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 8);
            examplesHintLabel.Name = "examplesHintLabel";
            examplesHintLabel.Size = new System.Drawing.Size(200, 36);
            examplesHintLabel.TabIndex = 1;
            examplesHintLabel.Tag = "muted";
            examplesHintLabel.Text = Ui.LaplaceExamplesHint;
            //
            // example3Button
            //
            example3Button.AccessibleName = Ui.LaplaceExample3;
            example3Button.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            example3Button.Name = "example3Button";
            example3Button.Size = new System.Drawing.Size(200, 34);
            example3Button.TabIndex = 2;
            example3Button.Text = Ui.LaplaceExample3;
            example3Button.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            example3Button.UseVisualStyleBackColor = true;
            example3Button.Click += exampleButton_Click;
            //
            // example4Button
            //
            example4Button.AccessibleName = Ui.LaplaceExample4;
            example4Button.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            example4Button.Name = "example4Button";
            example4Button.Size = new System.Drawing.Size(200, 34);
            example4Button.TabIndex = 3;
            example4Button.Text = Ui.LaplaceExample4;
            example4Button.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            example4Button.UseVisualStyleBackColor = true;
            example4Button.Click += exampleButton_Click;
            //
            // example5Button
            //
            example5Button.AccessibleName = Ui.LaplaceExample5;
            example5Button.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            example5Button.Name = "example5Button";
            example5Button.Size = new System.Drawing.Size(200, 34);
            example5Button.TabIndex = 4;
            example5Button.Text = Ui.LaplaceExample5;
            example5Button.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            example5Button.UseVisualStyleBackColor = true;
            example5Button.Click += exampleButton_Click;
            //
            // example6Button
            //
            example6Button.AccessibleName = Ui.LaplaceExample6;
            example6Button.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            example6Button.Name = "example6Button";
            example6Button.Size = new System.Drawing.Size(200, 34);
            example6Button.TabIndex = 5;
            example6Button.Text = Ui.LaplaceExample6;
            example6Button.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            example6Button.UseVisualStyleBackColor = true;
            example6Button.Click += exampleButton_Click;
            //
            // exampleForcedButton
            //
            exampleForcedButton.AccessibleName = Ui.LaplaceExampleForced;
            exampleForcedButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            exampleForcedButton.Name = "exampleForcedButton";
            exampleForcedButton.Size = new System.Drawing.Size(200, 34);
            exampleForcedButton.TabIndex = 6;
            exampleForcedButton.Text = Ui.LaplaceExampleForced;
            exampleForcedButton.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            exampleForcedButton.UseVisualStyleBackColor = true;
            exampleForcedButton.Click += exampleButton_Click;
            //
            // exampleThirdButton
            //
            exampleThirdButton.AccessibleName = Ui.LaplaceExampleThird;
            exampleThirdButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            exampleThirdButton.Name = "exampleThirdButton";
            exampleThirdButton.Size = new System.Drawing.Size(200, 34);
            exampleThirdButton.TabIndex = 7;
            exampleThirdButton.Text = Ui.LaplaceExampleThird;
            exampleThirdButton.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            exampleThirdButton.UseVisualStyleBackColor = true;
            exampleThirdButton.Click += exampleButton_Click;
            //
            // body
            //
            body.SplitterDistance = 210;
            //
            // workspace
            //
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            workspace.SplitterDistance = 420;
            //
            // canvasArea
            //
            canvasArea.AutoScroll = true;
            canvasArea.Controls.Add(solveActionButton);
            canvasArea.Controls.Add(conditionsPanel);
            canvasArea.Controls.Add(conditionsLabel);
            canvasArea.Controls.Add(problemLabel);
            canvasArea.Controls.Add(previewView);
            canvasArea.Controls.Add(previewLabel);
            canvasArea.Controls.Add(syntaxLabel);
            canvasArea.Controls.Add(equationTextBox);
            canvasArea.Controls.Add(equationLabel);
            canvasArea.Padding = new System.Windows.Forms.Padding(12);
            //
            // equationLabel
            //
            equationLabel.AccessibleName = Ui.LaplaceEquationLabel;
            equationLabel.Dock = System.Windows.Forms.DockStyle.Top;
            equationLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            equationLabel.Name = "equationLabel";
            equationLabel.Size = new System.Drawing.Size(400, 28);
            equationLabel.TabIndex = 0;
            equationLabel.Text = Ui.LaplaceEquationLabel;
            //
            // equationTextBox
            //
            equationTextBox.AccessibleDescription = Ui.LaplaceSyntaxHint;
            equationTextBox.AccessibleName = Ui.LaplaceEquationLabel;
            equationTextBox.Dock = System.Windows.Forms.DockStyle.Top;
            equationTextBox.Font = new System.Drawing.Font("Consolas", 14F);
            equationTextBox.Name = "equationTextBox";
            equationTextBox.PlaceholderText = Ui.LaplaceEquationPlaceholder;
            equationTextBox.Size = new System.Drawing.Size(400, 30);
            equationTextBox.TabIndex = 1;
            equationTextBox.TextChanged += equationTextBox_TextChanged;
            equationTextBox.KeyDown += field_KeyDown;
            //
            // syntaxLabel
            //
            syntaxLabel.AccessibleName = Ui.LaplaceSyntaxHint;
            syntaxLabel.Dock = System.Windows.Forms.DockStyle.Top;
            syntaxLabel.Name = "syntaxLabel";
            syntaxLabel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            syntaxLabel.Size = new System.Drawing.Size(400, 64);
            syntaxLabel.TabIndex = 2;
            syntaxLabel.Tag = "muted";
            syntaxLabel.Text = Ui.LaplaceSyntaxHint;
            //
            // previewLabel
            //
            previewLabel.AccessibleName = Ui.LaplacePreviewLabel;
            previewLabel.Dock = System.Windows.Forms.DockStyle.Top;
            previewLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            previewLabel.Name = "previewLabel";
            previewLabel.Size = new System.Drawing.Size(400, 24);
            previewLabel.TabIndex = 3;
            previewLabel.Text = Ui.LaplacePreviewLabel;
            //
            // previewView
            //
            previewView.AccessibleName = Ui.LaplacePreviewLabel;
            previewView.AccessibleRole = System.Windows.Forms.AccessibleRole.Graphic;
            previewView.Block = true;
            previewView.Dock = System.Windows.Forms.DockStyle.Top;
            previewView.Name = "previewView";
            previewView.Size = new System.Drawing.Size(400, 48);
            previewView.TabIndex = 4;
            //
            // problemLabel
            //
            problemLabel.AccessibleName = Ui.LaplaceErrorTitle;
            problemLabel.AccessibleRole = System.Windows.Forms.AccessibleRole.Alert;
            problemLabel.Dock = System.Windows.Forms.DockStyle.Top;
            problemLabel.Name = "problemLabel";
            problemLabel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            problemLabel.Size = new System.Drawing.Size(400, 48);
            problemLabel.TabIndex = 5;
            problemLabel.Tag = "problem";
            problemLabel.Visible = false;
            //
            // conditionsLabel
            //
            conditionsLabel.AccessibleName = Ui.LaplaceConditionsLabel;
            conditionsLabel.Dock = System.Windows.Forms.DockStyle.Top;
            conditionsLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            conditionsLabel.Name = "conditionsLabel";
            conditionsLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            conditionsLabel.Size = new System.Drawing.Size(400, 32);
            conditionsLabel.TabIndex = 6;
            conditionsLabel.Text = Ui.LaplaceConditionsLabel;
            //
            // conditionsPanel
            //
            conditionsPanel.AccessibleName = Ui.LaplaceConditionsLabel;
            conditionsPanel.AutoSize = true;
            conditionsPanel.Controls.Add(conditionsEmptyLabel);
            conditionsPanel.Dock = System.Windows.Forms.DockStyle.Top;
            conditionsPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            conditionsPanel.Name = "conditionsPanel";
            conditionsPanel.Size = new System.Drawing.Size(400, 40);
            conditionsPanel.TabIndex = 7;
            conditionsPanel.WrapContents = false;
            //
            // conditionsEmptyLabel
            //
            conditionsEmptyLabel.AccessibleName = Ui.LaplaceConditionsEmpty;
            conditionsEmptyLabel.Name = "conditionsEmptyLabel";
            conditionsEmptyLabel.Size = new System.Drawing.Size(380, 40);
            conditionsEmptyLabel.TabIndex = 0;
            conditionsEmptyLabel.Tag = "muted";
            conditionsEmptyLabel.Text = Ui.LaplaceConditionsEmpty;
            //
            // solveActionButton
            //
            solveActionButton.AccessibleName = Ui.LaplaceSolveButton;
            solveActionButton.Dock = System.Windows.Forms.DockStyle.Top;
            solveActionButton.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            solveActionButton.Name = "solveActionButton";
            solveActionButton.Size = new System.Drawing.Size(400, 40);
            solveActionButton.TabIndex = 8;
            solveActionButton.Text = Ui.LaplaceSolveButton;
            solveActionButton.UseVisualStyleBackColor = true;
            solveActionButton.Click += solve_Click;
            //
            // workspace.Panel2
            //
            workspace.Panel2.Controls.Add(resultsPanel);
            workspace.Panel2.Controls.Add(solutionLabel);
            //
            // solutionLabel
            //
            solutionLabel.AccessibleName = Ui.LaplaceSolutionLabel;
            solutionLabel.Dock = System.Windows.Forms.DockStyle.Top;
            solutionLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            solutionLabel.Name = "solutionLabel";
            solutionLabel.Padding = new System.Windows.Forms.Padding(12, 8, 12, 0);
            solutionLabel.Size = new System.Drawing.Size(300, 36);
            solutionLabel.TabIndex = 0;
            solutionLabel.Text = Ui.LaplaceSolutionLabel;
            //
            // resultsPanel
            //
            resultsPanel.AccessibleName = Ui.LaplaceSolutionLabel;
            resultsPanel.AutoScroll = true;
            resultsPanel.Controls.Add(solutionEmptyLabel);
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            resultsPanel.Name = "resultsPanel";
            resultsPanel.TabIndex = 1;
            resultsPanel.Resize += resultsPanel_Resize;
            //
            // solutionEmptyLabel
            //
            solutionEmptyLabel.AccessibleName = Ui.LaplaceSolutionEmpty;
            solutionEmptyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            solutionEmptyLabel.Name = "solutionEmptyLabel";
            solutionEmptyLabel.Padding = new System.Windows.Forms.Padding(12);
            solutionEmptyLabel.TabIndex = 0;
            solutionEmptyLabel.Tag = "muted";
            solutionEmptyLabel.Text = Ui.LaplaceSolutionEmpty;
            //
            // LaplaceForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(1280, 800);
            MinimumSize = new System.Drawing.Size(900, 560);
            Name = "LaplaceForm";
            Text = Ui.LaplaceWindowTitle;
            menuStrip.ResumeLayout(false);
            menuStrip.PerformLayout();
            toolStrip.ResumeLayout(false);
            toolStrip.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            palettePanel.ResumeLayout(false);
            palettePanel.PerformLayout();
            conditionsPanel.ResumeLayout(false);
            resultsPanel.ResumeLayout(false);
            canvasArea.ResumeLayout(false);
            canvasArea.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        private System.Windows.Forms.ToolStripMenuItem changeSectionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editMenu;
        private System.Windows.Forms.ToolStripMenuItem clearMenuItem;
        private System.Windows.Forms.ToolStripMenuItem taskMenu;
        private System.Windows.Forms.ToolStripMenuItem solveMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpMenu;
        private System.Windows.Forms.ToolStripMenuItem aboutMenuItem;
        private System.Windows.Forms.ToolStripButton solveButton;
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        private System.Windows.Forms.Label examplesLabel;
        private System.Windows.Forms.Label examplesHintLabel;
        private System.Windows.Forms.Button example3Button;
        private System.Windows.Forms.Button example4Button;
        private System.Windows.Forms.Button example5Button;
        private System.Windows.Forms.Button example6Button;
        private System.Windows.Forms.Button exampleForcedButton;
        private System.Windows.Forms.Button exampleThirdButton;
        private System.Windows.Forms.Label equationLabel;
        private System.Windows.Forms.TextBox equationTextBox;
        private System.Windows.Forms.Label syntaxLabel;
        private System.Windows.Forms.Label previewLabel;
        private BlokLab.WinForms.Formulas.MathView previewView;
        private System.Windows.Forms.Label problemLabel;
        private System.Windows.Forms.Label conditionsLabel;
        private System.Windows.Forms.FlowLayoutPanel conditionsPanel;
        private System.Windows.Forms.Label conditionsEmptyLabel;
        private System.Windows.Forms.Button solveActionButton;
        private System.Windows.Forms.Label solutionLabel;
        private System.Windows.Forms.Panel resultsPanel;
        private System.Windows.Forms.Label solutionEmptyLabel;
    }
}
