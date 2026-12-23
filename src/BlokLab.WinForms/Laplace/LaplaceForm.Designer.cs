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
            settingsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editMenu = new System.Windows.Forms.ToolStripMenuItem();
            undoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            redoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editSeparator = new System.Windows.Forms.ToolStripSeparator();
            clearMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            taskMenu = new System.Windows.Forms.ToolStripMenuItem();
            solveMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            aboutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            projectMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            savePdfMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            printMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyResultMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            fileSeparator = new System.Windows.Forms.ToolStripSeparator();
            cutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            pasteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            selectAllMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            shortcutsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            reportProblemMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpSeparator = new System.Windows.Forms.ToolStripSeparator();
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            example3MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            example4MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            example5MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            example6MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleForcedMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleThirdMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleRlMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleOscillatorMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleInertiaMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            examplesSeparator = new System.Windows.Forms.ToolStripSeparator();
            examplesMenu = new System.Windows.Forms.ToolStripMenuItem();
            toolTip = new System.Windows.Forms.ToolTip();
            toolboxPanel = new System.Windows.Forms.FlowLayoutPanel();
            fractionButton = new System.Windows.Forms.Button();
            powerButton = new System.Windows.Forms.Button();
            expButton = new System.Windows.Forms.Button();
            sinButton = new System.Windows.Forms.Button();
            cosButton = new System.Windows.Forms.Button();
            sinhButton = new System.Windows.Forms.Button();
            coshButton = new System.Windows.Forms.Button();
            parenthesesButton = new System.Windows.Forms.Button();
            stepButton = new System.Windows.Forms.Button();
            firstButton = new System.Windows.Forms.Button();
            secondButton = new System.Windows.Forms.Button();
            thirdButton = new System.Windows.Forms.Button();
            functionButton = new System.Windows.Forms.Button();
            omegaButton = new System.Windows.Forms.Button();
            alphaButton = new System.Windows.Forms.Button();
            tauButton = new System.Windows.Forms.Button();
            greekButton = new System.Windows.Forms.Button();
            variablesLabel = new System.Windows.Forms.Label();
            equationLabel = new System.Windows.Forms.Label();
            equationEditor = new BlokLab.WinForms.Formulas.EquationEditor();
            syntaxLabel = new System.Windows.Forms.Label();
            previewLabel = new System.Windows.Forms.Label();
            previewView = new BlokLab.WinForms.Formulas.MathView();
            resultBar = new System.Windows.Forms.Panel();
            resultView = new BlokLab.WinForms.Formulas.MathView();
            copyResultButton = new System.Windows.Forms.Button();
            problemLabel = new System.Windows.Forms.Label();
            conditionsLabel = new System.Windows.Forms.Label();
            conditionsPanel = new System.Windows.Forms.FlowLayoutPanel();
            conditionsEmptyLabel = new System.Windows.Forms.Label();
            solveActionButton = new System.Windows.Forms.Button();
            solveBar = new System.Windows.Forms.Panel();
            solutionLabel = new System.Windows.Forms.Label();
            resultsPanel = new System.Windows.Forms.Panel();
            solutionEmptyLabel = new System.Windows.Forms.Label();
            menuStrip.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            toolboxPanel.SuspendLayout();
            canvasArea.SuspendLayout();
            conditionsPanel.SuspendLayout();
            resultsPanel.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip
            //
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, examplesMenu, taskMenu, helpMenu });
            //
            // fileMenu
            //
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { savePdfMenuItem, printMenuItem, copyResultMenuItem, fileSeparator, settingsMenuItem, changeSectionMenuItem, exitMenuItem });
            fileMenu.Name = "fileMenu";
            fileMenu.Text = Ui.MenuFile;
            //
            // settingsMenuItem
            //
            settingsMenuItem.Name = "settingsMenuItem";
            settingsMenuItem.Text = Ui.MenuSettings;
            settingsMenuItem.Click += settingsMenuItem_Click;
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
            editMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { undoMenuItem, redoMenuItem, editSeparator, cutMenuItem, copyMenuItem, pasteMenuItem, selectAllMenuItem });
            editMenu.Name = "editMenu";
            editMenu.Text = Ui.MenuEdit;
            //
            // undoMenuItem
            //
            undoMenuItem.Name = "undoMenuItem";
            undoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z;
            undoMenuItem.Text = Ui.ShortcutUndo;
            undoMenuItem.Click += undoMenuItem_Click;
            //
            // redoMenuItem
            //
            redoMenuItem.Name = "redoMenuItem";
            redoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y;
            redoMenuItem.Text = Ui.ShortcutRedo;
            redoMenuItem.Click += redoMenuItem_Click;
            //
            // editSeparator
            //
            editSeparator.Name = "editSeparator";
            //
            // clearMenuItem
            //
            clearMenuItem.Name = "clearMenuItem";
            clearMenuItem.Text = Ui.LaplaceMenuClear;
            clearMenuItem.Click += clearMenuItem_Click;
            //
            // examplesMenu
            //
            examplesMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { example3MenuItem, example4MenuItem, example5MenuItem, example6MenuItem, exampleForcedMenuItem, exampleThirdMenuItem, examplesSeparator, exampleRlMenuItem, exampleOscillatorMenuItem, exampleInertiaMenuItem });
            examplesMenu.Name = "examplesMenu";
            examplesMenu.Text = Ui.LaplaceMenuExamples;
            //
            // example3MenuItem
            //
            example3MenuItem.Name = "example3MenuItem";
            example3MenuItem.Text = Ui.LaplaceExample3;
            example3MenuItem.Click += exampleMenuItem_Click;
            //
            // example4MenuItem
            //
            example4MenuItem.Name = "example4MenuItem";
            example4MenuItem.Text = Ui.LaplaceExample4;
            example4MenuItem.Click += exampleMenuItem_Click;
            //
            // example5MenuItem
            //
            example5MenuItem.Name = "example5MenuItem";
            example5MenuItem.Text = Ui.LaplaceExample5;
            example5MenuItem.Click += exampleMenuItem_Click;
            //
            // example6MenuItem
            //
            example6MenuItem.Name = "example6MenuItem";
            example6MenuItem.Text = Ui.LaplaceExample6;
            example6MenuItem.Click += exampleMenuItem_Click;
            //
            // exampleForcedMenuItem
            //
            exampleForcedMenuItem.Name = "exampleForcedMenuItem";
            exampleForcedMenuItem.Text = Ui.LaplaceExampleForced;
            exampleForcedMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleThirdMenuItem
            //
            exampleThirdMenuItem.Name = "exampleThirdMenuItem";
            exampleThirdMenuItem.Text = Ui.LaplaceExampleThird;
            exampleThirdMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleRlMenuItem
            //
            exampleRlMenuItem.Name = "exampleRlMenuItem";
            exampleRlMenuItem.Text = Ui.LaplaceExampleRl;
            exampleRlMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleOscillatorMenuItem
            //
            exampleOscillatorMenuItem.Name = "exampleOscillatorMenuItem";
            exampleOscillatorMenuItem.Text = Ui.LaplaceExampleOscillator;
            exampleOscillatorMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleInertiaMenuItem
            //
            exampleInertiaMenuItem.Name = "exampleInertiaMenuItem";
            exampleInertiaMenuItem.Text = Ui.LaplaceExampleInertia;
            exampleInertiaMenuItem.Click += exampleMenuItem_Click;
            //
            // examplesSeparator
            //
            examplesSeparator.Name = "examplesSeparator";
            //
            // taskMenu
            //
            taskMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { solveMenuItem, clearMenuItem });
            taskMenu.Name = "taskMenu";
            taskMenu.Text = Ui.LaplaceMenuTask;
            //
            // solveMenuItem
            //
            solveMenuItem.Name = "solveMenuItem";
            solveMenuItem.ShortcutKeyDisplayString = "Enter, F5";
            solveMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F5;
            solveMenuItem.Text = Ui.LaplaceSolve;
            solveMenuItem.Click += solve_Click;
            //
            // helpMenu
            //
            helpMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { shortcutsMenuItem, reportProblemMenuItem, helpSeparator, aboutMenuItem, projectMenuItem });
            helpMenu.Name = "helpMenu";
            helpMenu.Text = Ui.MenuHelpWindows;
            //
            // savePdfMenuItem
            //
            savePdfMenuItem.Available = false;
            savePdfMenuItem.Name = "savePdfMenuItem";
            savePdfMenuItem.Text = Ui.MenuSavePdf;
            //
            // printMenuItem
            //
            printMenuItem.Available = false;
            printMenuItem.Name = "printMenuItem";
            printMenuItem.Text = Ui.MenuPrint;
            //
            // copyResultMenuItem
            //
            copyResultMenuItem.Name = "copyResultMenuItem";
            copyResultMenuItem.Text = Ui.LaplaceMenuCopyResult;
            copyResultMenuItem.Click += copyResultMenuItem_Click;
            //
            // fileSeparator
            //
            fileSeparator.Name = "fileSeparator";
            //
            // cutMenuItem
            //
            cutMenuItem.ShortcutKeyDisplayString = "Ctrl+X";
            cutMenuItem.Name = "cutMenuItem";
            cutMenuItem.Text = Ui.EquationMenuCut;
            cutMenuItem.Click += cutMenuItem_Click;
            //
            // copyMenuItem
            //
            copyMenuItem.ShortcutKeyDisplayString = "Ctrl+C";
            copyMenuItem.Name = "copyMenuItem";
            copyMenuItem.Text = Ui.ShortcutCopy;
            copyMenuItem.Click += copyMenuItem_Click;
            //
            // pasteMenuItem
            //
            pasteMenuItem.ShortcutKeyDisplayString = "Ctrl+V";
            pasteMenuItem.Name = "pasteMenuItem";
            pasteMenuItem.Text = Ui.ShortcutPaste;
            pasteMenuItem.Click += pasteMenuItem_Click;
            //
            // selectAllMenuItem
            //
            selectAllMenuItem.ShortcutKeyDisplayString = "Ctrl+A";
            selectAllMenuItem.Name = "selectAllMenuItem";
            selectAllMenuItem.Text = Ui.EquationMenuSelectAll;
            selectAllMenuItem.Click += selectAllMenuItem_Click;
            //
            // shortcutsMenuItem
            //
            shortcutsMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F1;
            shortcutsMenuItem.Name = "shortcutsMenuItem";
            shortcutsMenuItem.Text = Ui.LaplaceMenuShortcuts;
            shortcutsMenuItem.Click += shortcutsMenuItem_Click;
            //
            // reportProblemMenuItem
            //
            reportProblemMenuItem.Name = "reportProblemMenuItem";
            reportProblemMenuItem.Text = Ui.MenuReportProblem;
            reportProblemMenuItem.Click += reportProblemMenuItem_Click;
            //
            // helpSeparator
            //
            helpSeparator.Name = "helpSeparator";
            //
            // aboutMenuItem
            //
            aboutMenuItem.Name = "aboutMenuItem";
            aboutMenuItem.Text = Ui.LaplaceMenuAbout;
            aboutMenuItem.Click += aboutMenuItem_Click;
            //
            // projectMenuItem
            //
            projectMenuItem.Name = "projectMenuItem";
            projectMenuItem.Text = Ui.MenuAbout;
            projectMenuItem.Click += projectMenuItem_Click;
            //
            // toolStrip
            //
            toolStrip.Visible = false;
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
            // body
            //
            body.Panel1Collapsed = true;
            body.SplitterDistance = 210;
            //
            // workspace
            //
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.None;
            workspace.SplitterDistance = 480;
            //
            // canvasArea
            //
            canvasArea.AutoScroll = true;
            canvasArea.Controls.Add(conditionsPanel);
            canvasArea.Controls.Add(conditionsLabel);
            canvasArea.Controls.Add(problemLabel);
            canvasArea.Controls.Add(variablesLabel);
            canvasArea.Controls.Add(previewView);
            canvasArea.Controls.Add(previewLabel);
            canvasArea.Controls.Add(syntaxLabel);
            canvasArea.Controls.Add(equationEditor);
            canvasArea.Controls.Add(toolboxPanel);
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
            // toolboxPanel
            //
            toolboxPanel.AccessibleName = Ui.LaplaceToolboxLabel;
            toolboxPanel.AccessibleRole = System.Windows.Forms.AccessibleRole.ToolBar;
            toolboxPanel.AutoSize = true;
            toolboxPanel.Controls.Add(fractionButton);
            toolboxPanel.Controls.Add(powerButton);
            toolboxPanel.Controls.Add(expButton);
            toolboxPanel.Controls.Add(sinButton);
            toolboxPanel.Controls.Add(cosButton);
            toolboxPanel.Controls.Add(sinhButton);
            toolboxPanel.Controls.Add(coshButton);
            toolboxPanel.Controls.Add(parenthesesButton);
            toolboxPanel.Controls.Add(stepButton);
            toolboxPanel.Controls.Add(firstButton);
            toolboxPanel.Controls.Add(secondButton);
            toolboxPanel.Controls.Add(thirdButton);
            toolboxPanel.Controls.Add(functionButton);
            toolboxPanel.Controls.Add(omegaButton);
            toolboxPanel.Controls.Add(alphaButton);
            toolboxPanel.Controls.Add(tauButton);
            toolboxPanel.Controls.Add(greekButton);
            toolboxPanel.Dock = System.Windows.Forms.DockStyle.Top;
            toolboxPanel.Name = "toolboxPanel";
            toolboxPanel.Padding = new System.Windows.Forms.Padding(0, 2, 0, 4);
            toolboxPanel.Size = new System.Drawing.Size(400, 40);
            toolboxPanel.TabIndex = 1;
            //
            // fractionButton
            //
            fractionButton.AccessibleDescription = Ui.LaplaceToolFractionHint;
            fractionButton.AccessibleName = Ui.LaplaceToolFraction;
            fractionButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            fractionButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            fractionButton.Name = "fractionButton";
            fractionButton.Size = new System.Drawing.Size(50, 34);
            fractionButton.TabIndex = 0;
            fractionButton.Text = Ui.LaplaceToolFraction;
            toolTip.SetToolTip(fractionButton, Ui.LaplaceToolFractionHint);
            fractionButton.UseVisualStyleBackColor = true;
            fractionButton.Click += toolButton_Click;
            //
            // powerButton
            //
            powerButton.AccessibleDescription = Ui.LaplaceToolPowerHint;
            powerButton.AccessibleName = Ui.LaplaceToolPower;
            powerButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            powerButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            powerButton.Name = "powerButton";
            powerButton.Size = new System.Drawing.Size(50, 34);
            powerButton.TabIndex = 1;
            powerButton.Text = Ui.LaplaceToolPower;
            toolTip.SetToolTip(powerButton, Ui.LaplaceToolPowerHint);
            powerButton.UseVisualStyleBackColor = true;
            powerButton.Click += toolButton_Click;
            //
            // expButton
            //
            expButton.AccessibleDescription = Ui.LaplaceToolExpHint;
            expButton.AccessibleName = Ui.LaplaceToolExp;
            expButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            expButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            expButton.Name = "expButton";
            expButton.Size = new System.Drawing.Size(50, 34);
            expButton.TabIndex = 2;
            expButton.Text = Ui.LaplaceToolExp;
            toolTip.SetToolTip(expButton, Ui.LaplaceToolExpHint);
            expButton.UseVisualStyleBackColor = true;
            expButton.Click += toolButton_Click;
            //
            // sinButton
            //
            sinButton.AccessibleDescription = Ui.LaplaceToolSinHint;
            sinButton.AccessibleName = Ui.LaplaceToolSin;
            sinButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            sinButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            sinButton.Name = "sinButton";
            sinButton.Size = new System.Drawing.Size(50, 34);
            sinButton.TabIndex = 3;
            sinButton.Text = Ui.LaplaceToolSin;
            toolTip.SetToolTip(sinButton, Ui.LaplaceToolSinHint);
            sinButton.UseVisualStyleBackColor = true;
            sinButton.Click += toolButton_Click;
            //
            // cosButton
            //
            cosButton.AccessibleDescription = Ui.LaplaceToolCosHint;
            cosButton.AccessibleName = Ui.LaplaceToolCos;
            cosButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            cosButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            cosButton.Name = "cosButton";
            cosButton.Size = new System.Drawing.Size(50, 34);
            cosButton.TabIndex = 4;
            cosButton.Text = Ui.LaplaceToolCos;
            toolTip.SetToolTip(cosButton, Ui.LaplaceToolCosHint);
            cosButton.UseVisualStyleBackColor = true;
            cosButton.Click += toolButton_Click;
            //
            // sinhButton
            //
            sinhButton.AccessibleDescription = Ui.LaplaceToolSinhHint;
            sinhButton.AccessibleName = Ui.LaplaceToolSinh;
            sinhButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            sinhButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            sinhButton.Name = "sinhButton";
            sinhButton.Size = new System.Drawing.Size(56, 34);
            sinhButton.TabIndex = 5;
            sinhButton.Text = Ui.LaplaceToolSinh;
            toolTip.SetToolTip(sinhButton, Ui.LaplaceToolSinhHint);
            sinhButton.UseVisualStyleBackColor = true;
            sinhButton.Click += toolButton_Click;
            //
            // coshButton
            //
            coshButton.AccessibleDescription = Ui.LaplaceToolCoshHint;
            coshButton.AccessibleName = Ui.LaplaceToolCosh;
            coshButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            coshButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            coshButton.Name = "coshButton";
            coshButton.Size = new System.Drawing.Size(56, 34);
            coshButton.TabIndex = 6;
            coshButton.Text = Ui.LaplaceToolCosh;
            toolTip.SetToolTip(coshButton, Ui.LaplaceToolCoshHint);
            coshButton.UseVisualStyleBackColor = true;
            coshButton.Click += toolButton_Click;
            //
            // parenthesesButton
            //
            parenthesesButton.AccessibleDescription = Ui.LaplaceToolParenthesesHint;
            parenthesesButton.AccessibleName = Ui.LaplaceToolParentheses;
            parenthesesButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            parenthesesButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            parenthesesButton.Name = "parenthesesButton";
            parenthesesButton.Size = new System.Drawing.Size(50, 34);
            parenthesesButton.TabIndex = 7;
            parenthesesButton.Text = Ui.LaplaceToolParentheses;
            toolTip.SetToolTip(parenthesesButton, Ui.LaplaceToolParenthesesHint);
            parenthesesButton.UseVisualStyleBackColor = true;
            parenthesesButton.Click += toolButton_Click;
            //
            // stepButton
            //
            stepButton.AccessibleDescription = Ui.LaplaceToolStepHint;
            stepButton.AccessibleName = Ui.LaplaceToolStep;
            stepButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            stepButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            stepButton.Name = "stepButton";
            stepButton.Size = new System.Drawing.Size(50, 34);
            stepButton.TabIndex = 8;
            stepButton.Text = Ui.LaplaceToolStep;
            toolTip.SetToolTip(stepButton, Ui.LaplaceToolStepHint);
            stepButton.UseVisualStyleBackColor = true;
            stepButton.Click += toolButton_Click;
            //
            // firstButton
            //
            firstButton.AccessibleDescription = Ui.LaplaceToolFirstHint;
            firstButton.AccessibleName = Ui.LaplaceToolFirst;
            firstButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            firstButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            firstButton.Name = "firstButton";
            firstButton.Size = new System.Drawing.Size(50, 34);
            firstButton.TabIndex = 9;
            firstButton.Text = Ui.LaplaceToolFirst;
            toolTip.SetToolTip(firstButton, Ui.LaplaceToolFirstHint);
            firstButton.UseVisualStyleBackColor = true;
            firstButton.Click += toolButton_Click;
            //
            // secondButton
            //
            secondButton.AccessibleDescription = Ui.LaplaceToolSecondHint;
            secondButton.AccessibleName = Ui.LaplaceToolSecond;
            secondButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            secondButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            secondButton.Name = "secondButton";
            secondButton.Size = new System.Drawing.Size(50, 34);
            secondButton.TabIndex = 10;
            secondButton.Text = Ui.LaplaceToolSecond;
            toolTip.SetToolTip(secondButton, Ui.LaplaceToolSecondHint);
            secondButton.UseVisualStyleBackColor = true;
            secondButton.Click += toolButton_Click;
            //
            // thirdButton
            //
            thirdButton.AccessibleDescription = Ui.LaplaceToolThirdHint;
            thirdButton.AccessibleName = Ui.LaplaceToolThird;
            thirdButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            thirdButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            thirdButton.Name = "thirdButton";
            thirdButton.Size = new System.Drawing.Size(50, 34);
            thirdButton.TabIndex = 11;
            thirdButton.Text = Ui.LaplaceToolThird;
            toolTip.SetToolTip(thirdButton, Ui.LaplaceToolThirdHint);
            thirdButton.UseVisualStyleBackColor = true;
            thirdButton.Click += toolButton_Click;
            //
            // functionButton
            //
            functionButton.AccessibleDescription = Ui.LaplaceToolFunctionHint;
            functionButton.AccessibleName = Ui.LaplaceToolFunction;
            functionButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            functionButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            functionButton.Name = "functionButton";
            functionButton.Size = new System.Drawing.Size(50, 34);
            functionButton.TabIndex = 12;
            functionButton.Text = Ui.LaplaceToolFunction;
            toolTip.SetToolTip(functionButton, Ui.LaplaceToolFunctionHint);
            functionButton.UseVisualStyleBackColor = true;
            functionButton.Click += toolButton_Click;
            //
            // omegaButton
            //
            omegaButton.AccessibleDescription = Ui.LaplaceToolGreekHint;
            omegaButton.AccessibleName = Ui.LaplaceToolOmega;
            omegaButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            omegaButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            omegaButton.Name = "omegaButton";
            omegaButton.Size = new System.Drawing.Size(50, 34);
            omegaButton.TabIndex = 13;
            omegaButton.Text = Ui.LaplaceToolOmega;
            toolTip.SetToolTip(omegaButton, Ui.LaplaceToolGreekHint);
            omegaButton.UseVisualStyleBackColor = true;
            omegaButton.Click += toolButton_Click;
            //
            // alphaButton
            //
            alphaButton.AccessibleDescription = Ui.LaplaceToolGreekHint;
            alphaButton.AccessibleName = Ui.LaplaceToolAlpha;
            alphaButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            alphaButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            alphaButton.Name = "alphaButton";
            alphaButton.Size = new System.Drawing.Size(50, 34);
            alphaButton.TabIndex = 14;
            alphaButton.Text = Ui.LaplaceToolAlpha;
            toolTip.SetToolTip(alphaButton, Ui.LaplaceToolGreekHint);
            alphaButton.UseVisualStyleBackColor = true;
            alphaButton.Click += toolButton_Click;
            //
            // tauButton
            //
            tauButton.AccessibleDescription = Ui.LaplaceToolGreekHint;
            tauButton.AccessibleName = Ui.LaplaceToolTau;
            tauButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            tauButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            tauButton.Name = "tauButton";
            tauButton.Size = new System.Drawing.Size(50, 34);
            tauButton.TabIndex = 15;
            tauButton.Text = Ui.LaplaceToolTau;
            toolTip.SetToolTip(tauButton, Ui.LaplaceToolGreekHint);
            tauButton.UseVisualStyleBackColor = true;
            tauButton.Click += toolButton_Click;
            //
            // greekButton
            //
            greekButton.AccessibleDescription = Ui.LaplaceToolGreekMoreHint;
            greekButton.AccessibleName = Ui.LaplaceToolGreekMore;
            greekButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            greekButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            greekButton.Name = "greekButton";
            greekButton.Size = new System.Drawing.Size(70, 34);
            greekButton.TabIndex = 16;
            greekButton.Text = Ui.LaplaceToolGreekMore;
            toolTip.SetToolTip(greekButton, Ui.LaplaceToolGreekMoreHint);
            greekButton.UseVisualStyleBackColor = true;
            greekButton.Click += greekButton_Click;
            //
            // equationEditor
            //
            equationEditor.AccessibleDescription = Ui.LaplaceSyntaxHint;
            equationEditor.AccessibleName = Ui.LaplaceEquationLabel;
            equationEditor.Dock = System.Windows.Forms.DockStyle.Top;
            equationEditor.Font = new System.Drawing.Font("Segoe UI", 16F);
            equationEditor.MinimumSize = new System.Drawing.Size(0, 56);
            equationEditor.Name = "equationEditor";
            equationEditor.Placeholder = Ui.LaplaceEquationPlaceholder;
            equationEditor.Size = new System.Drawing.Size(400, 56);
            equationEditor.TabIndex = 2;
            equationEditor.TextChanged += equationEditor_TextChanged;
            equationEditor.Leave += equationEditor_Leave;
            equationEditor.CopyFailed += equationEditor_CopyFailed;
            equationEditor.KeyDown += field_KeyDown;
            //
            // syntaxLabel
            //
            syntaxLabel.AccessibleName = Ui.LaplaceSyntaxHint;
            syntaxLabel.Dock = System.Windows.Forms.DockStyle.Top;
            syntaxLabel.Name = "syntaxLabel";
            syntaxLabel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            syntaxLabel.Size = new System.Drawing.Size(400, 72);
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
            previewLabel.Visible = false;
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
            previewView.Size = new System.Drawing.Size(400, 56);
            previewView.TabIndex = 4;
            //
            // variablesLabel
            //
            variablesLabel.AccessibleName = Ui.LaplacePreviewLabel;
            variablesLabel.Dock = System.Windows.Forms.DockStyle.Top;
            variablesLabel.Name = "variablesLabel";
            variablesLabel.Padding = new System.Windows.Forms.Padding(0, 2, 0, 6);
            variablesLabel.Size = new System.Drawing.Size(400, 28);
            variablesLabel.TabIndex = 5;
            variablesLabel.Tag = "muted";
            variablesLabel.Visible = false;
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
            problemLabel.Click += problemLabel_Click;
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
            conditionsEmptyLabel.Margin = new System.Windows.Forms.Padding(0);
            conditionsEmptyLabel.Name = "conditionsEmptyLabel";
            conditionsEmptyLabel.Size = new System.Drawing.Size(380, 40);
            conditionsEmptyLabel.TabIndex = 0;
            conditionsEmptyLabel.Tag = "muted";
            conditionsEmptyLabel.Text = Ui.LaplaceConditionsEmpty;
            //
            // solveActionButton
            //
            solveActionButton.AccessibleName = Ui.LaplaceSolveButton;
            solveActionButton.Dock = System.Windows.Forms.DockStyle.Fill;
            solveActionButton.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            solveActionButton.Name = "solveActionButton";
            solveActionButton.Size = new System.Drawing.Size(400, 40);
            solveActionButton.TabIndex = 8;
            solveActionButton.Text = Ui.LaplaceSolveButton;
            solveActionButton.UseVisualStyleBackColor = true;
            solveActionButton.Click += solve_Click;
            //
            // solveBar
            //
            solveBar.AccessibleName = Ui.LaplaceSolveButton;
            solveBar.Controls.Add(solveActionButton);
            solveBar.Dock = System.Windows.Forms.DockStyle.Bottom;
            solveBar.Name = "solveBar";
            solveBar.Padding = new System.Windows.Forms.Padding(12, 8, 12, 12);
            solveBar.Size = new System.Drawing.Size(400, 60);
            solveBar.TabIndex = 1;
            //
            // workspace.Panel1
            //
            workspace.Panel1.Controls.Add(solveBar);
            //
            // workspace.Panel2
            //
            workspace.Panel2.Controls.Add(resultsPanel);
            workspace.Panel2.Controls.Add(resultBar);
            workspace.Panel2.Controls.Add(solutionLabel);
            //
            // resultBar
            //
            resultBar.AccessibleName = Ui.LaplaceResultBar;
            resultBar.Controls.Add(resultView);
            resultBar.Controls.Add(copyResultButton);
            resultBar.Dock = System.Windows.Forms.DockStyle.Top;
            resultBar.Name = "resultBar";
            resultBar.Padding = new System.Windows.Forms.Padding(12, 4, 12, 4);
            resultBar.Size = new System.Drawing.Size(300, 64);
            resultBar.TabIndex = 2;
            resultBar.Visible = false;
            //
            // resultView
            //
            resultView.AccessibleName = Ui.LaplaceResultBar;
            resultView.AccessibleRole = System.Windows.Forms.AccessibleRole.Graphic;
            resultView.Block = true;
            resultView.Dock = System.Windows.Forms.DockStyle.Fill;
            resultView.Name = "resultView";
            resultView.TabIndex = 0;
            //
            // copyResultButton
            //
            copyResultButton.AccessibleName = Ui.LaplaceMenuCopyResult;
            copyResultButton.AutoSize = true;
            copyResultButton.Dock = System.Windows.Forms.DockStyle.Right;
            copyResultButton.Name = "copyResultButton";
            copyResultButton.TabIndex = 1;
            copyResultButton.Text = Ui.ShortcutCopy;
            toolTip.SetToolTip(copyResultButton, Ui.LaplaceCopyResultHint);
            copyResultButton.UseVisualStyleBackColor = true;
            copyResultButton.Click += copyResultMenuItem_Click;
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
            toolboxPanel.ResumeLayout(false);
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
        private System.Windows.Forms.ToolStripMenuItem settingsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editMenu;
        private System.Windows.Forms.ToolStripMenuItem undoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem redoMenuItem;
        private System.Windows.Forms.ToolStripSeparator editSeparator;
        private System.Windows.Forms.ToolStripMenuItem clearMenuItem;
        private System.Windows.Forms.ToolStripMenuItem taskMenu;
        private System.Windows.Forms.ToolStripMenuItem solveMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpMenu;
        private System.Windows.Forms.ToolStripMenuItem aboutMenuItem;
        private System.Windows.Forms.ToolStripMenuItem projectMenuItem;
        private System.Windows.Forms.ToolStripMenuItem savePdfMenuItem;
        private System.Windows.Forms.ToolStripMenuItem printMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyResultMenuItem;
        private System.Windows.Forms.ToolStripSeparator fileSeparator;
        private System.Windows.Forms.ToolStripMenuItem cutMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyMenuItem;
        private System.Windows.Forms.ToolStripMenuItem pasteMenuItem;
        private System.Windows.Forms.ToolStripMenuItem selectAllMenuItem;
        private System.Windows.Forms.ToolStripMenuItem shortcutsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem reportProblemMenuItem;
        private System.Windows.Forms.ToolStripSeparator helpSeparator;
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        private System.Windows.Forms.ToolStripMenuItem example3MenuItem;
        private System.Windows.Forms.ToolStripMenuItem example4MenuItem;
        private System.Windows.Forms.ToolStripMenuItem example5MenuItem;
        private System.Windows.Forms.ToolStripMenuItem example6MenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleForcedMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleThirdMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleRlMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleOscillatorMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleInertiaMenuItem;
        private System.Windows.Forms.ToolStripSeparator examplesSeparator;
        private System.Windows.Forms.ToolStripMenuItem examplesMenu;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.FlowLayoutPanel toolboxPanel;
        private System.Windows.Forms.Button fractionButton;
        private System.Windows.Forms.Button powerButton;
        private System.Windows.Forms.Button expButton;
        private System.Windows.Forms.Button sinButton;
        private System.Windows.Forms.Button cosButton;
        private System.Windows.Forms.Button sinhButton;
        private System.Windows.Forms.Button coshButton;
        private System.Windows.Forms.Button parenthesesButton;
        private System.Windows.Forms.Button stepButton;
        private System.Windows.Forms.Button firstButton;
        private System.Windows.Forms.Button secondButton;
        private System.Windows.Forms.Button thirdButton;
        private System.Windows.Forms.Button functionButton;
        private System.Windows.Forms.Button omegaButton;
        private System.Windows.Forms.Button alphaButton;
        private System.Windows.Forms.Button tauButton;
        private System.Windows.Forms.Button greekButton;
        private System.Windows.Forms.Label variablesLabel;
        private System.Windows.Forms.Label equationLabel;
        private BlokLab.WinForms.Formulas.EquationEditor equationEditor;
        private System.Windows.Forms.Label syntaxLabel;
        private System.Windows.Forms.Label previewLabel;
        private BlokLab.WinForms.Formulas.MathView previewView;
        private System.Windows.Forms.Label problemLabel;
        private System.Windows.Forms.Label conditionsLabel;
        private System.Windows.Forms.FlowLayoutPanel conditionsPanel;
        private System.Windows.Forms.Label conditionsEmptyLabel;
        private System.Windows.Forms.Button solveActionButton;
        private System.Windows.Forms.Panel solveBar;
        private System.Windows.Forms.Panel resultBar;
        private BlokLab.WinForms.Formulas.MathView resultView;
        private System.Windows.Forms.Button copyResultButton;
        private System.Windows.Forms.Label solutionLabel;
        private System.Windows.Forms.Panel resultsPanel;
        private System.Windows.Forms.Label solutionEmptyLabel;
    }
}
