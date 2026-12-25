// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical
{
    // Część okna tworzona przez projektanta Visual Studio.
    partial class ElectricalForm
    {
        #region Windows Form Designer generated code

        /// <summary>Required method for Designer support.</summary>
        // Buduje kontrolki okna.
        private void InitializeComponent()
        {
            // Menu „Plik”.
            fileMenu = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Zmień dział…”.
            changeSectionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Zakończ”.
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Menu „Przykłady”.
            examplesMenu = new System.Windows.Forms.ToolStripMenuItem();
            // Zadanie 2.
            example2MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Zadanie 3.
            example3MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Zadanie 4.
            example4MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Zadanie 5.
            example5MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Napis paska stanu.
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            // Etykieta pola zapisu.
            scriptLabel = new System.Windows.Forms.Label();
            // Podpowiedź.
            hintLabel = new System.Windows.Forms.Label();
            // Pole zapisu tekstowego.
            scriptTextBox = new System.Windows.Forms.TextBox();
            // Płótno obwodu.
            circuitCanvas = new BlokLab.WinForms.Electrical.CircuitCanvas();
            // Pasek wyboru i przycisku.
            questionsPanel = new System.Windows.Forms.FlowLayoutPanel();
            // Etykieta wyboru.
            questionsLabel = new System.Windows.Forms.Label();
            // Pole „Równanie”.
            equationCheckBox = new System.Windows.Forms.CheckBox();
            // Pole „Transmitancja”.
            transferCheckBox = new System.Windows.Forms.CheckBox();
            // Pole „Odpowiedź”.
            responseCheckBox = new System.Windows.Forms.CheckBox();
            // Pole „Równania stanu”.
            stateCheckBox = new System.Windows.Forms.CheckBox();
            // Przycisk „Rozwiąż”.
            solveButton = new System.Windows.Forms.Button();
            // Nagłówek panelu rozwiązania.
            solutionLabel = new System.Windows.Forms.Label();
            // Panel kroków.
            resultsPanel = new System.Windows.Forms.Panel();
            // Napis pustego panelu.
            emptyLabel = new System.Windows.Forms.Label();
            // Wstrzymujemy układ.
            menuStrip.SuspendLayout();
            // Pasek stanu.
            statusStrip.SuspendLayout();
            // Obszar treści.
            canvasArea.SuspendLayout();
            // Pasek wyboru.
            questionsPanel.SuspendLayout();
            // Panel kroków.
            resultsPanel.SuspendLayout();
            // Okno.
            SuspendLayout();
            //
            // menuStrip: menu okna
            //
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, examplesMenu });
            //
            // fileMenu: menu „Plik”
            //
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { changeSectionMenuItem, exitMenuItem });
            // Nazwa.
            fileMenu.Name = "fileMenu";
            // Napis.
            fileMenu.Text = Ui.MenuFile;
            //
            // changeSectionMenuItem: „Zmień dział…”
            //
            changeSectionMenuItem.Name = "changeSectionMenuItem";
            // Napis.
            changeSectionMenuItem.Text = Ui.MenuChangeSection;
            // Zdarzenie.
            changeSectionMenuItem.Click += changeSectionMenuItem_Click;
            //
            // exitMenuItem: „Zakończ”
            //
            exitMenuItem.Name = "exitMenuItem";
            // Napis.
            exitMenuItem.Text = Ui.MenuExit;
            // Zdarzenie.
            exitMenuItem.Click += exitMenuItem_Click;
            //
            // examplesMenu: menu „Przykłady”
            //
            examplesMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { example2MenuItem, example3MenuItem, example4MenuItem, example5MenuItem });
            // Nazwa.
            examplesMenu.Name = "examplesMenu";
            // Napis.
            examplesMenu.Text = Ui.MenuExamples;
            //
            // example2MenuItem: zadanie 2
            //
            example2MenuItem.Name = "example2MenuItem";
            // Napis.
            example2MenuItem.Text = Ui.ElectricalExample2;
            // Zdarzenie.
            example2MenuItem.Click += exampleMenuItem_Click;
            //
            // example3MenuItem: zadanie 3
            //
            example3MenuItem.Name = "example3MenuItem";
            // Napis.
            example3MenuItem.Text = Ui.ElectricalExample3;
            // Zdarzenie.
            example3MenuItem.Click += exampleMenuItem_Click;
            //
            // example4MenuItem: zadanie 4
            //
            example4MenuItem.Name = "example4MenuItem";
            // Napis.
            example4MenuItem.Text = Ui.ElectricalExample4;
            // Zdarzenie.
            example4MenuItem.Click += exampleMenuItem_Click;
            //
            // example5MenuItem: zadanie 5
            //
            example5MenuItem.Name = "example5MenuItem";
            // Napis.
            example5MenuItem.Text = Ui.ElectricalExample5;
            // Zdarzenie.
            example5MenuItem.Click += exampleMenuItem_Click;
            //
            // statusStrip: pasek stanu
            //
            statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { statusLabel });
            //
            // statusLabel: napis stanu
            //
            statusLabel.Name = "statusLabel";
            // Napis.
            statusLabel.Text = Ui.ElectricalReady;
            //
            // body: bez palety po lewej
            //
            body.Panel1Collapsed = true;
            //
            // workspace: pole zapisu po lewej, kroki po prawej
            //
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.None;
            // Podział.
            workspace.SplitterDistance = 440;
            // Kontrolki panelu kroków.
            workspace.Panel2.Controls.Add(resultsPanel);
            // Nagłówek.
            workspace.Panel2.Controls.Add(solutionLabel);
            //
            // canvasArea: pole zapisu i wybór
            //
            canvasArea.Controls.Add(scriptTextBox);
            // Pasek wyboru.
            canvasArea.Controls.Add(questionsPanel);
            // Podpowiedź.
            canvasArea.Controls.Add(hintLabel);
            // Etykieta.
            canvasArea.Controls.Add(scriptLabel);
            // Płótno na samej górze.
            canvasArea.Controls.Add(circuitCanvas);
            // Margines.
            canvasArea.Padding = new System.Windows.Forms.Padding(12);
            //
            // circuitCanvas: rysunek obwodu
            //
            circuitCanvas.AccessibleName = Ui.ElectricalCanvas;
            // Na górze.
            circuitCanvas.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            circuitCanvas.Name = "circuitCanvas";
            // Rozmiar.
            circuitCanvas.Size = new System.Drawing.Size(416, 320);
            // Kolejność.
            circuitCanvas.TabIndex = 2;
            //
            // scriptLabel: „Obwód (zapis tekstowy)”
            //
            scriptLabel.AccessibleName = Ui.ElectricalScriptLabel;
            // Na górze.
            scriptLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            scriptLabel.Name = "scriptLabel";
            // Rozmiar.
            scriptLabel.Size = new System.Drawing.Size(416, 24);
            // Napis.
            scriptLabel.Text = Ui.ElectricalScriptLabel;
            //
            // hintLabel: podpowiedź zapisu
            //
            hintLabel.AccessibleName = Ui.ElectricalHint;
            // Na górze, pod etykietą.
            hintLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            hintLabel.Name = "hintLabel";
            // Rozmiar.
            hintLabel.Size = new System.Drawing.Size(416, 48);
            // Styl wyciszony.
            hintLabel.Tag = "muted";
            // Napis.
            hintLabel.Text = Ui.ElectricalHint;
            //
            // scriptTextBox: zapis obwodu
            //
            scriptTextBox.AcceptsReturn = true;
            // Nazwa dostępności.
            scriptTextBox.AccessibleName = Ui.ElectricalScriptLabel;
            // Wypełnia resztę.
            scriptTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
            // Wiele linii.
            scriptTextBox.Multiline = true;
            // Nazwa.
            scriptTextBox.Name = "scriptTextBox";
            // Pasek przewijania.
            scriptTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            // Kolejność tabulacji.
            scriptTextBox.TabIndex = 0;
            // Bez zawijania.
            scriptTextBox.WordWrap = false;
            //
            // questionsPanel: wybór i przycisk
            //
            questionsPanel.AccessibleName = Ui.ElectricalQuestions;
            // Rozmiar do treści.
            questionsPanel.AutoSize = true;
            // Na dole.
            questionsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            // Kontrolki.
            questionsPanel.Controls.Add(questionsLabel);
            // Równanie.
            questionsPanel.Controls.Add(equationCheckBox);
            // Transmitancja.
            questionsPanel.Controls.Add(transferCheckBox);
            // Odpowiedź.
            questionsPanel.Controls.Add(responseCheckBox);
            // Stan.
            questionsPanel.Controls.Add(stateCheckBox);
            // Przycisk.
            questionsPanel.Controls.Add(solveButton);
            // Nazwa.
            questionsPanel.Name = "questionsPanel";
            // Margines.
            questionsPanel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
            // Kolejność tabulacji.
            questionsPanel.TabIndex = 1;
            //
            // questionsLabel: „Co policzyć”
            //
            questionsLabel.AccessibleName = Ui.ElectricalQuestions;
            // Rozmiar do treści.
            questionsLabel.AutoSize = true;
            // Pełna linia (przenosi pola do następnej).
            questionsPanel.SetFlowBreak(questionsLabel, true);
            // Nazwa.
            questionsLabel.Name = "questionsLabel";
            // Napis.
            questionsLabel.Text = Ui.ElectricalQuestions;
            //
            // equationCheckBox: „Równanie”
            //
            equationCheckBox.AccessibleName = Ui.ElectricalAskEquation;
            // Rozmiar do treści.
            equationCheckBox.AutoSize = true;
            // Nazwa.
            equationCheckBox.Name = "equationCheckBox";
            // Kolejność.
            equationCheckBox.TabIndex = 1;
            // Napis.
            equationCheckBox.Text = Ui.ElectricalAskEquation;
            //
            // transferCheckBox: „Transmitancja”
            //
            transferCheckBox.AccessibleName = Ui.ElectricalAskTransfer;
            // Rozmiar do treści.
            transferCheckBox.AutoSize = true;
            // Nazwa.
            transferCheckBox.Name = "transferCheckBox";
            // Kolejność.
            transferCheckBox.TabIndex = 2;
            // Napis.
            transferCheckBox.Text = Ui.ElectricalAskTransfer;
            //
            // responseCheckBox: „Odpowiedź”
            //
            responseCheckBox.AccessibleName = Ui.ElectricalAskResponse;
            // Rozmiar do treści.
            responseCheckBox.AutoSize = true;
            // Nazwa.
            responseCheckBox.Name = "responseCheckBox";
            // Kolejność.
            responseCheckBox.TabIndex = 3;
            // Napis.
            responseCheckBox.Text = Ui.ElectricalAskResponse;
            //
            // stateCheckBox: „Równania stanu”
            //
            stateCheckBox.AccessibleName = Ui.ElectricalAskState;
            // Rozmiar do treści.
            stateCheckBox.AutoSize = true;
            // Nazwa.
            stateCheckBox.Name = "stateCheckBox";
            // Kolejność.
            stateCheckBox.TabIndex = 4;
            // Napis.
            stateCheckBox.Text = Ui.ElectricalAskState;
            //
            // solveButton: „Rozwiąż”
            //
            solveButton.AccessibleName = Ui.ElectricalSolve;
            // Rozmiar do treści.
            solveButton.AutoSize = true;
            // Nazwa.
            solveButton.Name = "solveButton";
            // Kolejność.
            solveButton.TabIndex = 5;
            // Napis.
            solveButton.Text = Ui.ElectricalSolve;
            // Zdarzenie.
            solveButton.Click += solveButton_Click;
            // Zmiana zapisu rysuje obwód.
            scriptTextBox.TextChanged += scriptTextBox_TextChanged;
            //
            // solutionLabel: nagłówek „Rozwiązanie”
            //
            solutionLabel.AccessibleName = Ui.ElectricalSolution;
            // Na górze.
            solutionLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            solutionLabel.Name = "solutionLabel";
            // Margines.
            solutionLabel.Padding = new System.Windows.Forms.Padding(12, 8, 0, 0);
            // Rozmiar.
            solutionLabel.Size = new System.Drawing.Size(460, 32);
            // Napis.
            solutionLabel.Text = Ui.ElectricalSolution;
            //
            // resultsPanel: kroki rozwiązania
            //
            resultsPanel.AccessibleName = Ui.ElectricalSolution;
            // Przewijanie.
            resultsPanel.AutoScroll = true;
            // Napis pustego panelu.
            resultsPanel.Controls.Add(emptyLabel);
            // Wypełnia resztę.
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            // Nazwa.
            resultsPanel.Name = "resultsPanel";
            // Kolejność.
            resultsPanel.TabIndex = 1;
            // Zmiana rozmiaru.
            resultsPanel.Resize += resultsPanel_Resize;
            //
            // emptyLabel: napis pustego panelu
            //
            emptyLabel.AccessibleName = Ui.ElectricalEmpty;
            // Na górze.
            emptyLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Nazwa.
            emptyLabel.Name = "emptyLabel";
            // Margines.
            emptyLabel.Padding = new System.Windows.Forms.Padding(12);
            // Rozmiar.
            emptyLabel.Size = new System.Drawing.Size(460, 80);
            // Styl wyciszony.
            emptyLabel.Tag = "muted";
            // Napis.
            emptyLabel.Text = Ui.ElectricalEmpty;
            //
            // ElectricalForm: okno działu
            //
            Name = "ElectricalForm";
            // Tytuł.
            Text = Ui.ElectricalTitle;
            // Wznawiamy układ.
            menuStrip.ResumeLayout(false);
            // Menu.
            menuStrip.PerformLayout();
            // Pasek stanu.
            statusStrip.ResumeLayout(false);
            // Pasek stanu.
            statusStrip.PerformLayout();
            // Pasek wyboru.
            questionsPanel.ResumeLayout(false);
            // Pasek wyboru.
            questionsPanel.PerformLayout();
            // Obszar treści.
            canvasArea.ResumeLayout(false);
            // Obszar treści.
            canvasArea.PerformLayout();
            // Panel kroków.
            resultsPanel.ResumeLayout(false);
            // Okno.
            ResumeLayout(false);
            // Okno.
            PerformLayout();
        }

        #endregion

        // Menu „Plik”.
        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        // „Zmień dział…”.
        private System.Windows.Forms.ToolStripMenuItem changeSectionMenuItem;
        // „Zakończ”.
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        // Menu „Przykłady”.
        private System.Windows.Forms.ToolStripMenuItem examplesMenu;
        // Zadanie 2.
        private System.Windows.Forms.ToolStripMenuItem example2MenuItem;
        // Zadanie 3.
        private System.Windows.Forms.ToolStripMenuItem example3MenuItem;
        // Zadanie 4.
        private System.Windows.Forms.ToolStripMenuItem example4MenuItem;
        // Zadanie 5.
        private System.Windows.Forms.ToolStripMenuItem example5MenuItem;
        // Napis stanu.
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        // Etykieta pola.
        private System.Windows.Forms.Label scriptLabel;
        // Podpowiedź.
        private System.Windows.Forms.Label hintLabel;
        // Pole zapisu.
        private System.Windows.Forms.TextBox scriptTextBox;
        // Płótno obwodu.
        private BlokLab.WinForms.Electrical.CircuitCanvas circuitCanvas;
        // Pasek wyboru.
        private System.Windows.Forms.FlowLayoutPanel questionsPanel;
        // Etykieta wyboru.
        private System.Windows.Forms.Label questionsLabel;
        // Pole „Równanie”.
        private System.Windows.Forms.CheckBox equationCheckBox;
        // Pole „Transmitancja”.
        private System.Windows.Forms.CheckBox transferCheckBox;
        // Pole „Odpowiedź”.
        private System.Windows.Forms.CheckBox responseCheckBox;
        // Pole „Równania stanu”.
        private System.Windows.Forms.CheckBox stateCheckBox;
        // Przycisk.
        private System.Windows.Forms.Button solveButton;
        // Nagłówek panelu.
        private System.Windows.Forms.Label solutionLabel;
        // Panel kroków.
        private System.Windows.Forms.Panel resultsPanel;
        // Napis pustego panelu.
        private System.Windows.Forms.Label emptyLabel;
    }
}
