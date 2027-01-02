namespace BlokLab.WinForms.Mechanical
{
    partial class MechanicalForm
    {
        #region Windows Form Designer generated code

        // Tworzy kontrolki okna (kod w kształcie projektanta Visual Studio).
        private void InitializeComponent()
        {
            // Menu Plik.
            fileMenu = new System.Windows.Forms.ToolStripMenuItem();
            // Zmiana działu.
            changeSectionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Zapis PDF.
            savePdfMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Zamknięcie okna.
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Menu Przykłady.
            examplesMenu = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 1.
            example1MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 2.
            example2MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 3.
            example3MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 4.
            example4MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 5.
            example5MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 6.
            example6MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 7.
            example7MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 8.
            example8MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 9.
            example9MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykład 10.
            example10MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pasek stanu.
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            // Rysunek układu.
            mechanicalCanvas = new BlokLab.WinForms.Mechanical.MechanicalCanvas();
            // Podpis pola zapisu.
            scriptLabel = new System.Windows.Forms.Label();
            // Podpowiedź zapisu.
            hintLabel = new System.Windows.Forms.Label();
            // Pole zapisu układu.
            scriptTextBox = new System.Windows.Forms.TextBox();
            // Panel przycisku.
            questionsPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Przycisk Rozwiąż.
            solveButton = new System.Windows.Forms.Button();
            // Nagłówek kroków.
            solutionLabel = new System.Windows.Forms.Label();
            // Panel kroków.
            resultsPanel = new System.Windows.Forms.Panel();
            // Napis pustego panelu.
            emptyLabel = new System.Windows.Forms.Label();
            // Wstrzymanie układu: menuStrip.
            menuStrip.SuspendLayout();
            // Wstrzymanie układu: statusStrip.
            statusStrip.SuspendLayout();
            // Pasek elementów.
            partsToolStrip = new System.Windows.Forms.ToolStrip();
            // Przycisk: masa.
            massToolButton = new System.Windows.Forms.ToolStripButton();
            // Przycisk: sprężyna.
            springToolButton = new System.Windows.Forms.ToolStripButton();
            // Przycisk: tłumik.
            damperToolButton = new System.Windows.Forms.ToolStripButton();
            // Przycisk: wejście.
            inputToolButton = new System.Windows.Forms.ToolStripButton();
            // Przycisk: wyjście.
            outputToolButton = new System.Windows.Forms.ToolStripButton();
            // Menu elementu na rysunku.
            partMenu = new System.Windows.Forms.ContextMenuStrip();
            // Zmiana wartości.
            partValueMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Usunięcie.
            partDeleteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Wstrzymanie układu: pasek elementów.
            partsToolStrip.SuspendLayout();
            // Wstrzymanie układu: menu elementu.
            partMenu.SuspendLayout();
            // Wstrzymanie układu: canvasArea.
            canvasArea.SuspendLayout();
            // Wstrzymanie układu: questionsPanel.
            questionsPanel.SuspendLayout();
            // Wstrzymanie układu: resultsPanel.
            resultsPanel.SuspendLayout();
            // Wstrzymanie układu okna.
            SuspendLayout();
            //
            // menuStrip
            //
            // Menu okna.
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, examplesMenu });
            //
            // fileMenu
            //
            // Pozycje menu Plik.
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { changeSectionMenuItem, savePdfMenuItem, exitMenuItem });
            // Nazwa.
            fileMenu.Name = "fileMenu";
            // Napis.
            fileMenu.Text = Ui.MenuFile;
            //
            // changeSectionMenuItem
            //
            // Nazwa.
            changeSectionMenuItem.Name = "changeSectionMenuItem";
            // Napis.
            changeSectionMenuItem.Text = Ui.MenuChangeSection;
            // Zdarzenie.
            changeSectionMenuItem.Click += changeSectionMenuItem_Click;
            //
            // savePdfMenuItem
            //
            // Nazwa.
            savePdfMenuItem.Name = "savePdfMenuItem";
            // Skrót Ctrl+P.
            savePdfMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P;
            // Napis.
            savePdfMenuItem.Text = Ui.MenuSavePdf;
            // Zdarzenie.
            savePdfMenuItem.Click += savePdfMenuItem_Click;
            //
            // exitMenuItem
            //
            // Nazwa.
            exitMenuItem.Name = "exitMenuItem";
            // Napis.
            exitMenuItem.Text = Ui.MenuExit;
            // Zdarzenie.
            exitMenuItem.Click += exitMenuItem_Click;
            //
            // examplesMenu
            //
            // Pozycje menu Przykłady.
            examplesMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { example1MenuItem, example2MenuItem, example3MenuItem, example4MenuItem, example5MenuItem, example6MenuItem, example7MenuItem, example8MenuItem, example9MenuItem, example10MenuItem });
            // Nazwa.
            examplesMenu.Name = "examplesMenu";
            // Napis.
            examplesMenu.Text = Ui.MenuExamples;
            //
            // example1MenuItem
            //
            // Nazwa.
            example1MenuItem.Name = "example1MenuItem";
            // Napis.
            example1MenuItem.Text = Ui.MechanicalExample1;
            // Zdarzenie.
            example1MenuItem.Click += exampleMenuItem_Click;
            //
            // example2MenuItem
            //
            // Nazwa.
            example2MenuItem.Name = "example2MenuItem";
            // Napis.
            example2MenuItem.Text = Ui.MechanicalExample2;
            // Zdarzenie.
            example2MenuItem.Click += exampleMenuItem_Click;
            //
            // example3MenuItem
            //
            // Nazwa.
            example3MenuItem.Name = "example3MenuItem";
            // Napis.
            example3MenuItem.Text = Ui.MechanicalExample3;
            // Zdarzenie.
            example3MenuItem.Click += exampleMenuItem_Click;
            //
            // example4MenuItem
            //
            // Nazwa.
            example4MenuItem.Name = "example4MenuItem";
            // Napis.
            example4MenuItem.Text = Ui.MechanicalExample4;
            // Zdarzenie.
            example4MenuItem.Click += exampleMenuItem_Click;
            //
            // example5MenuItem
            //
            // Nazwa.
            example5MenuItem.Name = "example5MenuItem";
            // Napis.
            example5MenuItem.Text = Ui.MechanicalExample5;
            // Zdarzenie.
            example5MenuItem.Click += exampleMenuItem_Click;
            //
            // example6MenuItem
            //
            // Nazwa.
            example6MenuItem.Name = "example6MenuItem";
            // Napis.
            example6MenuItem.Text = Ui.MechanicalExample6;
            // Zdarzenie.
            example6MenuItem.Click += exampleMenuItem_Click;
            //
            // example7MenuItem
            //
            // Nazwa.
            example7MenuItem.Name = "example7MenuItem";
            // Napis.
            example7MenuItem.Text = Ui.MechanicalExample7;
            // Zdarzenie.
            example7MenuItem.Click += exampleMenuItem_Click;
            //
            // example8MenuItem
            //
            // Nazwa.
            example8MenuItem.Name = "example8MenuItem";
            // Napis.
            example8MenuItem.Text = Ui.MechanicalExample8;
            // Zdarzenie.
            example8MenuItem.Click += exampleMenuItem_Click;
            //
            // example9MenuItem
            //
            // Nazwa.
            example9MenuItem.Name = "example9MenuItem";
            // Napis.
            example9MenuItem.Text = Ui.MechanicalExample9;
            // Zdarzenie.
            example9MenuItem.Click += exampleMenuItem_Click;
            //
            // example10MenuItem
            //
            // Nazwa.
            example10MenuItem.Name = "example10MenuItem";
            // Napis.
            example10MenuItem.Text = Ui.MechanicalExample10;
            // Zdarzenie.
            example10MenuItem.Click += exampleMenuItem_Click;
            //
            // statusStrip
            //
            // Pozycje paska stanu.
            statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { statusLabel });
            //
            // statusLabel
            //
            // Nazwa.
            statusLabel.Name = "statusLabel";
            // Napis.
            statusLabel.Text = Ui.MechanicalReady;
            //
            // body: bez palety narzędzi
            //
            // Ukryta paleta.
            body.Panel1Collapsed = true;
            //
            // workspace: zapis po lewej, kroki po prawej
            //
            // Bez stałego panelu.
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.None;
            // Szerokość lewej części.
            workspace.SplitterDistance = 480;
            // Panel kroków.
            workspace.Panel2.Controls.Add(resultsPanel);
            // Nagłówek kroków.
            workspace.Panel2.Controls.Add(solutionLabel);
            //
            // canvasArea: zapis i rysunek
            //
            // Pole zapisu (wypełnia resztę).
            canvasArea.Controls.Add(scriptTextBox);
            // Przycisk na dole.
            canvasArea.Controls.Add(questionsPanel);
            // Podpowiedź.
            canvasArea.Controls.Add(hintLabel);
            // Podpis pola.
            canvasArea.Controls.Add(scriptLabel);
            // Rysunek pod paskiem.
            canvasArea.Controls.Add(mechanicalCanvas);
            // Pasek elementów na samej górze.
            canvasArea.Controls.Add(partsToolStrip);
            // Margines.
            canvasArea.Padding = new System.Windows.Forms.Padding(12);
            //
            // partsToolStrip: pasek elementów układu
            //
            // Nazwa dostępna.
            partsToolStrip.AccessibleName = Ui.MechanicalTools;
            // Bez uchwytu.
            partsToolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            // Przyciski.
            partsToolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { massToolButton, springToolButton, damperToolButton, inputToolButton, outputToolButton });
            // Nazwa.
            partsToolStrip.Name = "partsToolStrip";
            // Kolejność.
            partsToolStrip.TabIndex = 4;
            //
            // massToolButton: masa
            //
            // Tylko napis.
            massToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            // Nazwa.
            massToolButton.Name = "massToolButton";
            // Napis.
            massToolButton.Text = Ui.MechanicalToolMass;
            // Podpowiedź.
            massToolButton.ToolTipText = Ui.MechanicalToolMassTip;
            // Zdarzenie.
            massToolButton.Click += massToolButton_Click;
            //
            // springToolButton: sprężyna
            //
            // Tylko napis.
            springToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            // Nazwa.
            springToolButton.Name = "springToolButton";
            // Napis.
            springToolButton.Text = Ui.MechanicalToolSpring;
            // Podpowiedź.
            springToolButton.ToolTipText = Ui.MechanicalToolSpringTip;
            // Zdarzenie.
            springToolButton.Click += springToolButton_Click;
            //
            // damperToolButton: tłumik
            //
            // Tylko napis.
            damperToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            // Nazwa.
            damperToolButton.Name = "damperToolButton";
            // Napis.
            damperToolButton.Text = Ui.MechanicalToolDamper;
            // Podpowiedź.
            damperToolButton.ToolTipText = Ui.MechanicalToolDamperTip;
            // Zdarzenie.
            damperToolButton.Click += damperToolButton_Click;
            //
            // inputToolButton: wejście
            //
            // Tylko napis.
            inputToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            // Nazwa.
            inputToolButton.Name = "inputToolButton";
            // Napis.
            inputToolButton.Text = Ui.MechanicalToolInput;
            // Podpowiedź.
            inputToolButton.ToolTipText = Ui.MechanicalToolInputTip;
            // Zdarzenie.
            inputToolButton.Click += inputToolButton_Click;
            //
            // outputToolButton: wyjście
            //
            // Tylko napis.
            outputToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            // Nazwa.
            outputToolButton.Name = "outputToolButton";
            // Napis.
            outputToolButton.Text = Ui.MechanicalToolOutput;
            // Podpowiedź.
            outputToolButton.ToolTipText = Ui.MechanicalToolOutputTip;
            // Zdarzenie.
            outputToolButton.Click += outputToolButton_Click;
            //
            // partMenu: menu elementu na rysunku
            //
            // Pozycje.
            partMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { partValueMenuItem, partDeleteMenuItem });
            // Nazwa.
            partMenu.Name = "partMenu";
            //
            // partValueMenuItem: zmiana wartości
            //
            // Nazwa.
            partValueMenuItem.Name = "partValueMenuItem";
            // Napis.
            partValueMenuItem.Text = Ui.MechanicalMenuValue;
            // Zdarzenie.
            partValueMenuItem.Click += partValueMenuItem_Click;
            //
            // partDeleteMenuItem: usunięcie
            //
            // Nazwa.
            partDeleteMenuItem.Name = "partDeleteMenuItem";
            // Napis.
            partDeleteMenuItem.Text = Ui.MechanicalMenuDelete;
            // Zdarzenie.
            partDeleteMenuItem.Click += partDeleteMenuItem_Click;
            //
            // mechanicalCanvas
            //
            // Nazwa dostępna.
            mechanicalCanvas.AccessibleName = Ui.MechanicalCanvasName;
            // Na górze.
            mechanicalCanvas.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            mechanicalCanvas.Name = "mechanicalCanvas";
            // Rozmiar.
            mechanicalCanvas.Size = new System.Drawing.Size(456, 280);
            // Kolejność.
            mechanicalCanvas.TabIndex = 3;
            // Prawy przycisk: menu elementu.
            mechanicalCanvas.MouseUp += mechanicalCanvas_MouseUp;
            //
            // scriptLabel
            //
            // Nazwa dostępna.
            scriptLabel.AccessibleName = Ui.MechanicalScriptLabel;
            // Na górze.
            scriptLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            scriptLabel.Name = "scriptLabel";
            // Odstęp.
            scriptLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            // Rozmiar.
            scriptLabel.Size = new System.Drawing.Size(456, 30);
            // Napis.
            scriptLabel.Text = Ui.MechanicalScriptLabel;
            //
            // hintLabel
            //
            // Nazwa dostępna.
            hintLabel.AccessibleName = Ui.MechanicalHint;
            // Na górze.
            hintLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            hintLabel.Name = "hintLabel";
            // Rozmiar.
            hintLabel.Size = new System.Drawing.Size(456, 64);
            // Styl: przygaszony.
            hintLabel.Tag = "muted";
            // Napis.
            hintLabel.Text = Ui.MechanicalHint;
            //
            // scriptTextBox
            //
            // Enter w polu.
            scriptTextBox.AcceptsReturn = true;
            // Nazwa dostępna.
            scriptTextBox.AccessibleName = Ui.MechanicalScriptLabel;
            // Wypełnia.
            scriptTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
            // Wiele linii.
            scriptTextBox.Multiline = true;
            // Nazwa.
            scriptTextBox.Name = "scriptTextBox";
            // Pasek przewijania.
            scriptTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            // Kolejność.
            scriptTextBox.TabIndex = 0;
            // Bez zawijania.
            scriptTextBox.WordWrap = false;
            // Zdarzenie.
            scriptTextBox.TextChanged += scriptTextBox_TextChanged;
            //
            // questionsPanel
            //
            // Nazwa dostępna.
            questionsPanel.AccessibleName = Ui.MechanicalSolve;
            // Rozmiar z zawartości.
            questionsPanel.AutoSize = true;
            // Na dole.
            questionsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            // Przycisk.
            questionsPanel.Controls.Add(solveButton);
            // Nazwa.
            questionsPanel.Name = "questionsPanel";
            // Odstęp.
            questionsPanel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            // Kolejność.
            questionsPanel.TabIndex = 1;
            //
            // solveButton
            //
            // Nazwa dostępna.
            solveButton.AccessibleName = Ui.MechanicalSolve;
            // Rozmiar z napisu.
            solveButton.AutoSize = true;
            // Nazwa.
            solveButton.Name = "solveButton";
            // Kolejność.
            solveButton.TabIndex = 0;
            // Napis.
            solveButton.Text = Ui.MechanicalSolve;
            // Zdarzenie.
            solveButton.Click += solveButton_Click;
            //
            // solutionLabel
            //
            // Nazwa dostępna.
            solutionLabel.AccessibleName = Ui.MechanicalSolution;
            // Na górze.
            solutionLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            solutionLabel.Name = "solutionLabel";
            // Odstęp.
            solutionLabel.Padding = new System.Windows.Forms.Padding(12, 8, 0, 0);
            // Rozmiar.
            solutionLabel.Size = new System.Drawing.Size(460, 32);
            // Napis.
            solutionLabel.Text = Ui.MechanicalSolution;
            //
            // resultsPanel
            //
            // Nazwa dostępna.
            resultsPanel.AccessibleName = Ui.MechanicalSolution;
            // Przewijanie.
            resultsPanel.AutoScroll = true;
            // Napis pustego panelu.
            resultsPanel.Controls.Add(emptyLabel);
            // Wypełnia.
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            // Nazwa.
            resultsPanel.Name = "resultsPanel";
            // Kolejność.
            resultsPanel.TabIndex = 1;
            // Zdarzenie.
            resultsPanel.Resize += resultsPanel_Resize;
            //
            // emptyLabel
            //
            // Nazwa dostępna.
            emptyLabel.AccessibleName = Ui.MechanicalEmpty;
            // Na górze.
            emptyLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            emptyLabel.Name = "emptyLabel";
            // Odstęp.
            emptyLabel.Padding = new System.Windows.Forms.Padding(12);
            // Rozmiar.
            emptyLabel.Size = new System.Drawing.Size(460, 80);
            // Styl: przygaszony.
            emptyLabel.Tag = "muted";
            // Napis.
            emptyLabel.Text = Ui.MechanicalEmpty;
            //
            // MechanicalForm
            //
            // Nazwa.
            Name = "MechanicalForm";
            // Tytuł.
            Text = Ui.MechanicalTitle;
            // Wznowienie układu: menuStrip.
            menuStrip.ResumeLayout(false);
            // Przeliczenie układu: menuStrip.
            menuStrip.PerformLayout();
            // Wznowienie układu: statusStrip.
            statusStrip.ResumeLayout(false);
            // Przeliczenie układu: statusStrip.
            statusStrip.PerformLayout();
            // Wznowienie układu: questionsPanel.
            questionsPanel.ResumeLayout(false);
            // Przeliczenie układu: questionsPanel.
            questionsPanel.PerformLayout();
            // Wznowienie: pasek elementów.
            partsToolStrip.ResumeLayout(false);
            // Wznowienie: menu elementu.
            partMenu.ResumeLayout(false);
            // Wznowienie: canvasArea.
            canvasArea.ResumeLayout(false);
            // Przeliczenie układu: canvasArea.
            canvasArea.PerformLayout();
            // Wznowienie układu: resultsPanel.
            resultsPanel.ResumeLayout(false);
            // Wznowienie układu okna.
            ResumeLayout(false);
            // Przeliczenie układu okna.
            PerformLayout();
        }

        #endregion

        // Pasek elementów.
        private System.Windows.Forms.ToolStrip partsToolStrip;
        // Przycisk: masa.
        private System.Windows.Forms.ToolStripButton massToolButton;
        // Przycisk: sprężyna.
        private System.Windows.Forms.ToolStripButton springToolButton;
        // Przycisk: tłumik.
        private System.Windows.Forms.ToolStripButton damperToolButton;
        // Przycisk: wejście.
        private System.Windows.Forms.ToolStripButton inputToolButton;
        // Przycisk: wyjście.
        private System.Windows.Forms.ToolStripButton outputToolButton;
        // Menu elementu na rysunku.
        private System.Windows.Forms.ContextMenuStrip partMenu;
        // Zmiana wartości.
        private System.Windows.Forms.ToolStripMenuItem partValueMenuItem;
        // Usunięcie.
        private System.Windows.Forms.ToolStripMenuItem partDeleteMenuItem;
        // Menu Plik.
        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        // Zmiana działu.
        private System.Windows.Forms.ToolStripMenuItem changeSectionMenuItem;
        // Zapis PDF.
        private System.Windows.Forms.ToolStripMenuItem savePdfMenuItem;
        // Zamknięcie okna.
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        // Menu Przykłady.
        private System.Windows.Forms.ToolStripMenuItem examplesMenu;
        // Przykład 1.
        private System.Windows.Forms.ToolStripMenuItem example1MenuItem;
        // Przykład 2.
        private System.Windows.Forms.ToolStripMenuItem example2MenuItem;
        // Przykład 3.
        private System.Windows.Forms.ToolStripMenuItem example3MenuItem;
        // Przykład 4.
        private System.Windows.Forms.ToolStripMenuItem example4MenuItem;
        // Przykład 5.
        private System.Windows.Forms.ToolStripMenuItem example5MenuItem;
        // Przykład 6.
        private System.Windows.Forms.ToolStripMenuItem example6MenuItem;
        // Przykład 7.
        private System.Windows.Forms.ToolStripMenuItem example7MenuItem;
        // Przykład 8.
        private System.Windows.Forms.ToolStripMenuItem example8MenuItem;
        // Przykład 9.
        private System.Windows.Forms.ToolStripMenuItem example9MenuItem;
        // Przykład 10.
        private System.Windows.Forms.ToolStripMenuItem example10MenuItem;
        // Pasek stanu.
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        // Rysunek układu.
        private BlokLab.WinForms.Mechanical.MechanicalCanvas mechanicalCanvas;
        // Podpis pola zapisu.
        private System.Windows.Forms.Label scriptLabel;
        // Podpowiedź zapisu.
        private System.Windows.Forms.Label hintLabel;
        // Pole zapisu układu.
        private System.Windows.Forms.TextBox scriptTextBox;
        // Panel przycisku.
        private System.Windows.Forms.FlowLayoutPanel questionsPanel;
        // Przycisk Rozwiąż.
        private System.Windows.Forms.Button solveButton;
        // Nagłówek kroków.
        private System.Windows.Forms.Label solutionLabel;
        // Panel kroków.
        private System.Windows.Forms.Panel resultsPanel;
        // Napis pustego panelu.
        private System.Windows.Forms.Label emptyLabel;
    }
}
