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
            viewMenu = new System.Windows.Forms.ToolStripMenuItem();
            tableMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            aboutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            solveButton = new System.Windows.Forms.ToolStripButton();
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            kindsLabel = new System.Windows.Forms.Label();
            inverseKindButton = new BlokLab.WinForms.Laplace.LaplaceKindButton();
            forwardKindButton = new BlokLab.WinForms.Laplace.LaplaceKindButton();
            equationKindButton = new BlokLab.WinForms.Laplace.LaplaceKindButton();
            systemKindButton = new BlokLab.WinForms.Laplace.LaplaceKindButton();
            convolutionKindButton = new BlokLab.WinForms.Laplace.LaplaceKindButton();
            limitsKindButton = new BlokLab.WinForms.Laplace.LaplaceKindButton();
            kindToolTip = new System.Windows.Forms.ToolTip();
            taskLabel = new System.Windows.Forms.Label();
            taskTextBox = new System.Windows.Forms.TextBox();
            previewLabel = new System.Windows.Forms.Label();
            previewPanel = new System.Windows.Forms.Panel();
            solutionLabel = new System.Windows.Forms.Label();
            solutionEmptyLabel = new System.Windows.Forms.Label();
            menuStrip.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            palettePanel.SuspendLayout();
            canvasArea.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip
            //
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, taskMenu, viewMenu, helpMenu });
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
            solveMenuItem.Enabled = false;
            solveMenuItem.Name = "solveMenuItem";
            solveMenuItem.ShortcutKeyDisplayString = Ui.EditorSolveShortcut;
            solveMenuItem.Text = Ui.LaplaceSolve;
            //
            // viewMenu
            //
            viewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tableMenuItem });
            viewMenu.Name = "viewMenu";
            viewMenu.Text = Ui.MenuView;
            //
            // tableMenuItem
            //
            tableMenuItem.Enabled = false;
            tableMenuItem.Name = "tableMenuItem";
            tableMenuItem.ShortcutKeyDisplayString = "F2";
            tableMenuItem.Text = Ui.LaplaceMenuTable;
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
            solveButton.Enabled = false;
            solveButton.Name = "solveButton";
            solveButton.Text = Ui.LaplaceSolve;
            solveButton.ToolTipText = Ui.EditorSolveShortcut;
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
            palettePanel.Controls.Add(kindsLabel);
            palettePanel.Controls.Add(inverseKindButton);
            palettePanel.Controls.Add(forwardKindButton);
            palettePanel.Controls.Add(equationKindButton);
            palettePanel.Controls.Add(systemKindButton);
            palettePanel.Controls.Add(convolutionKindButton);
            palettePanel.Controls.Add(limitsKindButton);
            //
            // kindsLabel
            //
            kindsLabel.AccessibleName = Ui.LaplaceKindsLabel;
            kindsLabel.AutoSize = true;
            kindsLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            kindsLabel.Margin = new System.Windows.Forms.Padding(4, 8, 4, 8);
            kindsLabel.Name = "kindsLabel";
            kindsLabel.TabIndex = 0;
            kindsLabel.Text = Ui.LaplaceKindsLabel;
            //
            // inverseKindButton
            //
            inverseKindButton.AccessibleName = Ui.LaplaceKindInverse;
            inverseKindButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            inverseKindButton.Kind = BlokLab.Engine.Laplace.LaplaceTaskKind.Inverse;
            inverseKindButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            inverseKindButton.Name = "inverseKindButton";
            inverseKindButton.Sign = Ui.LaplaceSignInverse;
            inverseKindButton.Size = new System.Drawing.Size(96, 72);
            inverseKindButton.TabIndex = 1;
            inverseKindButton.Text = Ui.LaplaceKindInverse;
            inverseKindButton.UseVisualStyleBackColor = true;
            inverseKindButton.Click += kindButton_Click;
            //
            // forwardKindButton
            //
            forwardKindButton.AccessibleName = Ui.LaplaceKindForward;
            forwardKindButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            forwardKindButton.Kind = BlokLab.Engine.Laplace.LaplaceTaskKind.Forward;
            forwardKindButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            forwardKindButton.Name = "forwardKindButton";
            forwardKindButton.Sign = Ui.LaplaceSignForward;
            forwardKindButton.Size = new System.Drawing.Size(96, 72);
            forwardKindButton.TabIndex = 2;
            forwardKindButton.Text = Ui.LaplaceKindForward;
            forwardKindButton.UseVisualStyleBackColor = true;
            forwardKindButton.Click += kindButton_Click;
            //
            // equationKindButton
            //
            equationKindButton.AccessibleName = Ui.LaplaceKindEquation;
            equationKindButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            equationKindButton.Kind = BlokLab.Engine.Laplace.LaplaceTaskKind.DifferentialEquation;
            equationKindButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            equationKindButton.Name = "equationKindButton";
            equationKindButton.Sign = Ui.LaplaceSignEquation;
            equationKindButton.Size = new System.Drawing.Size(96, 72);
            equationKindButton.TabIndex = 3;
            equationKindButton.Text = Ui.LaplaceKindEquation;
            equationKindButton.UseVisualStyleBackColor = true;
            equationKindButton.Click += kindButton_Click;
            //
            // systemKindButton
            //
            systemKindButton.AccessibleName = Ui.LaplaceKindSystem;
            systemKindButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            systemKindButton.Kind = BlokLab.Engine.Laplace.LaplaceTaskKind.EquationSystem;
            systemKindButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            systemKindButton.Name = "systemKindButton";
            systemKindButton.Sign = Ui.LaplaceSignSystem;
            systemKindButton.Size = new System.Drawing.Size(96, 72);
            systemKindButton.TabIndex = 4;
            systemKindButton.Text = Ui.LaplaceKindSystem;
            systemKindButton.UseVisualStyleBackColor = true;
            systemKindButton.Click += kindButton_Click;
            //
            // convolutionKindButton
            //
            convolutionKindButton.AccessibleName = Ui.LaplaceKindConvolution;
            convolutionKindButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            convolutionKindButton.Kind = BlokLab.Engine.Laplace.LaplaceTaskKind.Convolution;
            convolutionKindButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            convolutionKindButton.Name = "convolutionKindButton";
            convolutionKindButton.Sign = Ui.LaplaceSignConvolution;
            convolutionKindButton.Size = new System.Drawing.Size(96, 72);
            convolutionKindButton.TabIndex = 5;
            convolutionKindButton.Text = Ui.LaplaceKindConvolution;
            convolutionKindButton.UseVisualStyleBackColor = true;
            convolutionKindButton.Click += kindButton_Click;
            //
            // limitsKindButton
            //
            limitsKindButton.AccessibleName = Ui.LaplaceKindLimits;
            limitsKindButton.Font = new System.Drawing.Font("Segoe UI", 8F);
            limitsKindButton.Kind = BlokLab.Engine.Laplace.LaplaceTaskKind.LimitValues;
            limitsKindButton.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
            limitsKindButton.Name = "limitsKindButton";
            limitsKindButton.Sign = Ui.LaplaceSignLimits;
            limitsKindButton.Size = new System.Drawing.Size(96, 72);
            limitsKindButton.TabIndex = 6;
            limitsKindButton.Text = Ui.LaplaceKindLimits;
            limitsKindButton.UseVisualStyleBackColor = true;
            limitsKindButton.Click += kindButton_Click;
            //
            // canvasArea
            //
            canvasArea.Controls.Add(taskTextBox);
            canvasArea.Controls.Add(previewPanel);
            canvasArea.Controls.Add(previewLabel);
            canvasArea.Controls.Add(taskLabel);
            canvasArea.Padding = new System.Windows.Forms.Padding(12);
            //
            // workspace.Panel2
            //
            workspace.Panel2.Controls.Add(solutionEmptyLabel);
            workspace.Panel2.Controls.Add(solutionLabel);
            //
            // taskLabel
            //
            taskLabel.AccessibleName = Ui.LaplaceTaskLabel;
            taskLabel.Dock = System.Windows.Forms.DockStyle.Top;
            taskLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            taskLabel.Name = "taskLabel";
            taskLabel.Size = new System.Drawing.Size(500, 26);
            taskLabel.TabIndex = 0;
            taskLabel.Text = Ui.LaplaceTaskLabel;
            //
            // taskTextBox
            //
            taskTextBox.AcceptsReturn = true;
            taskTextBox.AccessibleDescription = Ui.LaplaceTaskHint;
            taskTextBox.AccessibleName = Ui.LaplaceTaskLabel;
            taskTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
            taskTextBox.Font = new System.Drawing.Font("Consolas", 12F);
            taskTextBox.Multiline = true;
            taskTextBox.Name = "taskTextBox";
            taskTextBox.PlaceholderText = Ui.LaplaceTaskHint;
            taskTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            taskTextBox.TabIndex = 1;
            //
            // previewLabel
            //
            previewLabel.AccessibleName = Ui.LaplacePreviewLabel;
            previewLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            previewLabel.Name = "previewLabel";
            previewLabel.Size = new System.Drawing.Size(500, 26);
            previewLabel.TabIndex = 2;
            previewLabel.Text = Ui.LaplacePreviewLabel;
            //
            // previewPanel
            //
            previewPanel.AccessibleName = Ui.LaplacePreviewLabel;
            previewPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            previewPanel.Name = "previewPanel";
            previewPanel.Size = new System.Drawing.Size(500, 160);
            previewPanel.TabIndex = 3;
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
            // solutionEmptyLabel
            //
            solutionEmptyLabel.AccessibleName = Ui.LaplaceSolutionEmpty;
            solutionEmptyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            solutionEmptyLabel.Name = "solutionEmptyLabel";
            solutionEmptyLabel.Padding = new System.Windows.Forms.Padding(12);
            solutionEmptyLabel.TabIndex = 1;
            solutionEmptyLabel.Text = Ui.LaplaceSolutionEmpty;
            //
            // LaplaceForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(1100, 720);
            MinimumSize = new System.Drawing.Size(800, 520);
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
        private System.Windows.Forms.ToolStripMenuItem viewMenu;
        private System.Windows.Forms.ToolStripMenuItem tableMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpMenu;
        private System.Windows.Forms.ToolStripMenuItem aboutMenuItem;
        private System.Windows.Forms.ToolStripButton solveButton;
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        private System.Windows.Forms.Label kindsLabel;
        private BlokLab.WinForms.Laplace.LaplaceKindButton inverseKindButton;
        private BlokLab.WinForms.Laplace.LaplaceKindButton forwardKindButton;
        private BlokLab.WinForms.Laplace.LaplaceKindButton equationKindButton;
        private BlokLab.WinForms.Laplace.LaplaceKindButton systemKindButton;
        private BlokLab.WinForms.Laplace.LaplaceKindButton convolutionKindButton;
        private BlokLab.WinForms.Laplace.LaplaceKindButton limitsKindButton;
        private System.Windows.Forms.ToolTip kindToolTip;
        private System.Windows.Forms.Label taskLabel;
        private System.Windows.Forms.TextBox taskTextBox;
        private System.Windows.Forms.Label previewLabel;
        private System.Windows.Forms.Panel previewPanel;
        private System.Windows.Forms.Label solutionLabel;
        private System.Windows.Forms.Label solutionEmptyLabel;
    }
}
