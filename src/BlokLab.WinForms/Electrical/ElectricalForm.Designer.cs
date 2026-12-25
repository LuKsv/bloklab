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
            // Pozycja „Zapisz rozwiązanie jako PDF…”.
            savePdfMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód ze zdjęcia.
            photoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Zakończ”.
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Menu „Edycja”.
            editMenu = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „cofnij”.
            undoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „ponów”.
            redoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „obróć”.
            rotateMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „usuń”.
            deleteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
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
            // Kreska oddzielająca zadania zestawu od innych obwodów.
            examplesSeparator = new System.Windows.Forms.ToolStripSeparator();
            // Obwód: RL: napięcie cewki.
            example6MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: RL: prąd w obwodzie.
            example7MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: RLC szeregowy: napięcie kondensatora.
            example8MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: RLC szeregowy: napięcie cewki.
            example9MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: RLC równoległy za rezystorem.
            example10MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: Źródło prądu i równoległe RC.
            example11MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: Dzielnik rezystorów z kondensatorem.
            example12MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: Drabinka RC dwóch ogniw.
            example13MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: Mostek RC: napięcie przekątnej.
            example14MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Obwód: RC z liczbami: skok jednostkowy.
            example15MenuItem = new System.Windows.Forms.ToolStripMenuItem();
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
            // Pasek elementów obwodu.
            toolsStrip = new System.Windows.Forms.ToolStrip();
            // Menu elementu (prawy przycisk na płótnie).
            partMenu = new System.Windows.Forms.ContextMenuStrip();
            // Pozycja menu elementu: napięcie wyjściowe.
            outputVoltageMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja menu elementu: prąd wyjściowy.
            outputCurrentMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja menu elementu: wartość.
            valueMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja menu elementu: wymuszenie.
            forcingMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja menu elementu: warunek początkowy.
            initialMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja menu elementu: obrót.
            partRotateMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja menu elementu: usunięcie.
            partDeleteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Narzędzie: zaznaczanie.
            selectToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: rezystor.
            resistorToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: cewka.
            inductorToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: kondensator.
            capacitorToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: źródło napięcia.
            voltageSourceToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: źródło prądu.
            currentSourceToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: masa.
            groundToolButton = new System.Windows.Forms.ToolStripButton();
            // Narzędzie: przewód.
            wireToolButton = new System.Windows.Forms.ToolStripButton();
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
            // Pasek elementów.
            toolsStrip.SuspendLayout();
            // Menu elementu.
            partMenu.SuspendLayout();
            // Pasek wyboru.
            questionsPanel.SuspendLayout();
            // Panel kroków.
            resultsPanel.SuspendLayout();
            // Okno.
            SuspendLayout();
            //
            // menuStrip: menu okna
            //
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, examplesMenu });
            //
            // fileMenu: menu „Plik”
            //
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { changeSectionMenuItem, photoMenuItem, savePdfMenuItem, exitMenuItem });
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
            // editMenu: menu „Edycja” rysunku obwodu
            //
            editMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { undoMenuItem, redoMenuItem, rotateMenuItem, deleteMenuItem });
            // Nazwa.
            editMenu.Name = "editMenu";
            // Napis.
            editMenu.Text = Ui.MenuEdit;
            // Przed otwarciem: dostępność pozycji.
            editMenu.DropDownOpening += editMenu_DropDownOpening;
            //
            // undoMenuItem: cofnij
            //
            undoMenuItem.Name = "undoMenuItem";
            // Skrót (obsługiwany na płótnie, żeby pole tekstowe miało swoje Ctrl+Z).
            undoMenuItem.ShortcutKeyDisplayString = Ui.EditorUndoShortcut;
            // Napis.
            undoMenuItem.Text = Ui.ShortcutUndo;
            // Zdarzenie.
            undoMenuItem.Click += undoMenuItem_Click;
            //
            // redoMenuItem: ponów
            //
            redoMenuItem.Name = "redoMenuItem";
            // Skrót (obsługiwany na płótnie, żeby pole tekstowe miało swoje Ctrl+Z).
            redoMenuItem.ShortcutKeyDisplayString = Ui.EditorRedoShortcut;
            // Napis.
            redoMenuItem.Text = Ui.ShortcutRedo;
            // Zdarzenie.
            redoMenuItem.Click += redoMenuItem_Click;
            //
            // rotateMenuItem: obróć
            //
            rotateMenuItem.Name = "rotateMenuItem";
            // Skrót (obsługiwany na płótnie, żeby pole tekstowe miało swoje Ctrl+Z).
            rotateMenuItem.ShortcutKeyDisplayString = Ui.ElectricalRotateKeys;
            // Napis.
            rotateMenuItem.Text = Ui.ElectricalRotate;
            // Zdarzenie.
            rotateMenuItem.Click += rotateMenuItem_Click;
            //
            // deleteMenuItem: usuń
            //
            deleteMenuItem.Name = "deleteMenuItem";
            // Skrót (obsługiwany na płótnie, żeby pole tekstowe miało swoje Ctrl+Z).
            deleteMenuItem.ShortcutKeyDisplayString = Ui.ElectricalDeleteKeys;
            // Napis.
            deleteMenuItem.Text = Ui.ElectricalDelete;
            // Zdarzenie.
            deleteMenuItem.Click += deleteMenuItem_Click;
            //
            // savePdfMenuItem: zapis rozwiązania do PDF
            //
            savePdfMenuItem.Name = "savePdfMenuItem";
            // Skrót.
            savePdfMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P;
            // Napis.
            savePdfMenuItem.Text = Ui.MenuSavePdf;
            // Zdarzenie.
            savePdfMenuItem.Click += savePdfMenuItem_Click;
            // 
            // photoMenuItem: obwód ze zdjęcia zadania
            // 
            photoMenuItem.Name = "photoMenuItem";
            photoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.O;
            photoMenuItem.Text = Ui.ElectricalPhotoMenu;
            photoMenuItem.Click += photoMenuItem_Click;
            //
            // examplesMenu: menu „Przykłady”
            //
            examplesMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { example2MenuItem, example3MenuItem, example4MenuItem, example5MenuItem, examplesSeparator, example6MenuItem, example7MenuItem, example8MenuItem, example9MenuItem, example10MenuItem, example11MenuItem, example12MenuItem, example13MenuItem, example14MenuItem, example15MenuItem });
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
            // examplesSeparator: kreska
            // 
            examplesSeparator.Name = "examplesSeparator";
            // 
            // example6MenuItem: RL: napięcie cewki
            // 
            example6MenuItem.Name = "example6MenuItem";
            example6MenuItem.Text = Ui.ElectricalExample6;
            example6MenuItem.Click += exampleMenuItem_Click;
            // 
            // example7MenuItem: RL: prąd w obwodzie
            // 
            example7MenuItem.Name = "example7MenuItem";
            example7MenuItem.Text = Ui.ElectricalExample7;
            example7MenuItem.Click += exampleMenuItem_Click;
            // 
            // example8MenuItem: RLC szeregowy: napięcie kondensatora
            // 
            example8MenuItem.Name = "example8MenuItem";
            example8MenuItem.Text = Ui.ElectricalExample8;
            example8MenuItem.Click += exampleMenuItem_Click;
            // 
            // example9MenuItem: RLC szeregowy: napięcie cewki
            // 
            example9MenuItem.Name = "example9MenuItem";
            example9MenuItem.Text = Ui.ElectricalExample9;
            example9MenuItem.Click += exampleMenuItem_Click;
            // 
            // example10MenuItem: RLC równoległy za rezystorem
            // 
            example10MenuItem.Name = "example10MenuItem";
            example10MenuItem.Text = Ui.ElectricalExample10;
            example10MenuItem.Click += exampleMenuItem_Click;
            // 
            // example11MenuItem: Źródło prądu i równoległe RC
            // 
            example11MenuItem.Name = "example11MenuItem";
            example11MenuItem.Text = Ui.ElectricalExample11;
            example11MenuItem.Click += exampleMenuItem_Click;
            // 
            // example12MenuItem: Dzielnik rezystorów z kondensatorem
            // 
            example12MenuItem.Name = "example12MenuItem";
            example12MenuItem.Text = Ui.ElectricalExample12;
            example12MenuItem.Click += exampleMenuItem_Click;
            // 
            // example13MenuItem: Drabinka RC dwóch ogniw
            // 
            example13MenuItem.Name = "example13MenuItem";
            example13MenuItem.Text = Ui.ElectricalExample13;
            example13MenuItem.Click += exampleMenuItem_Click;
            // 
            // example14MenuItem: Mostek RC: napięcie przekątnej
            // 
            example14MenuItem.Name = "example14MenuItem";
            example14MenuItem.Text = Ui.ElectricalExample14;
            example14MenuItem.Click += exampleMenuItem_Click;
            // 
            // example15MenuItem: RC z liczbami: skok jednostkowy
            // 
            example15MenuItem.Name = "example15MenuItem";
            example15MenuItem.Text = Ui.ElectricalExample15;
            example15MenuItem.Click += exampleMenuItem_Click;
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
            // Płótno pod paskiem elementów.
            canvasArea.Controls.Add(circuitCanvas);
            // Pasek elementów na samej górze.
            canvasArea.Controls.Add(toolsStrip);
            // Margines.
            canvasArea.Padding = new System.Windows.Forms.Padding(12);
            //
            // toolsStrip: pasek elementów obwodu
            //
            toolsStrip.AccessibleName = Ui.ElectricalToolbar;
            // Bez uchwytu.
            toolsStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            // Narzędzia w kolejności.
            toolsStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { selectToolButton, resistorToolButton, inductorToolButton, capacitorToolButton, voltageSourceToolButton, currentSourceToolButton, groundToolButton, wireToolButton });
            // Nazwa.
            toolsStrip.Name = "toolsStrip";
            // Kolejność.
            toolsStrip.TabIndex = 3;
            //
            // selectToolButton: zaznaczanie
            //
            selectToolButton.AccessibleName = Ui.ElectricalToolSelect;
            // Ikona i napis.
            selectToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            selectToolButton.Name = "selectToolButton";
            // Napis.
            selectToolButton.Text = Ui.ElectricalToolSelect;
            // Kliknięcie wybiera narzędzie.
            selectToolButton.Click += toolButton_Click;
            //
            // resistorToolButton: rezystor
            //
            resistorToolButton.AccessibleName = Ui.ElectricalToolResistor;
            // Ikona i napis.
            resistorToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            resistorToolButton.Name = "resistorToolButton";
            // Napis.
            resistorToolButton.Text = Ui.ElectricalToolResistor;
            // Kliknięcie wybiera narzędzie.
            resistorToolButton.Click += toolButton_Click;
            //
            // inductorToolButton: cewka
            //
            inductorToolButton.AccessibleName = Ui.ElectricalToolInductor;
            // Ikona i napis.
            inductorToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            inductorToolButton.Name = "inductorToolButton";
            // Napis.
            inductorToolButton.Text = Ui.ElectricalToolInductor;
            // Kliknięcie wybiera narzędzie.
            inductorToolButton.Click += toolButton_Click;
            //
            // capacitorToolButton: kondensator
            //
            capacitorToolButton.AccessibleName = Ui.ElectricalToolCapacitor;
            // Ikona i napis.
            capacitorToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            capacitorToolButton.Name = "capacitorToolButton";
            // Napis.
            capacitorToolButton.Text = Ui.ElectricalToolCapacitor;
            // Kliknięcie wybiera narzędzie.
            capacitorToolButton.Click += toolButton_Click;
            //
            // voltageSourceToolButton: źródło napięcia
            //
            voltageSourceToolButton.AccessibleName = Ui.ElectricalToolVoltageSource;
            // Ikona i napis.
            voltageSourceToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            voltageSourceToolButton.Name = "voltageSourceToolButton";
            // Napis.
            voltageSourceToolButton.Text = Ui.ElectricalToolVoltageSource;
            // Kliknięcie wybiera narzędzie.
            voltageSourceToolButton.Click += toolButton_Click;
            //
            // currentSourceToolButton: źródło prądu
            //
            currentSourceToolButton.AccessibleName = Ui.ElectricalToolCurrentSource;
            // Ikona i napis.
            currentSourceToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            currentSourceToolButton.Name = "currentSourceToolButton";
            // Napis.
            currentSourceToolButton.Text = Ui.ElectricalToolCurrentSource;
            // Kliknięcie wybiera narzędzie.
            currentSourceToolButton.Click += toolButton_Click;
            //
            // groundToolButton: masa
            //
            groundToolButton.AccessibleName = Ui.ElectricalToolGround;
            // Ikona i napis.
            groundToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            groundToolButton.Name = "groundToolButton";
            // Napis.
            groundToolButton.Text = Ui.ElectricalToolGround;
            // Kliknięcie wybiera narzędzie.
            groundToolButton.Click += toolButton_Click;
            //
            // wireToolButton: przewód
            //
            wireToolButton.AccessibleName = Ui.ElectricalToolWire;
            // Ikona i napis.
            wireToolButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            // Nazwa.
            wireToolButton.Name = "wireToolButton";
            // Napis.
            wireToolButton.Text = Ui.ElectricalToolWire;
            // Kliknięcie wybiera narzędzie.
            wireToolButton.Click += toolButton_Click;
            //
            // partMenu: menu elementu obwodu
            //
            partMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { outputVoltageMenuItem, outputCurrentMenuItem, valueMenuItem, forcingMenuItem, initialMenuItem, partRotateMenuItem, partDeleteMenuItem });
            // Nazwa.
            partMenu.Name = "partMenu";
            //
            // outputVoltageMenuItem: napięcie wyjściowe
            //
            outputVoltageMenuItem.Name = "outputVoltageMenuItem";
            // Napis.
            outputVoltageMenuItem.Text = Ui.ElectricalMenuOutputVoltage;
            // Zdarzenie.
            outputVoltageMenuItem.Click += outputVoltageMenuItem_Click;
            //
            // outputCurrentMenuItem: prąd wyjściowy
            //
            outputCurrentMenuItem.Name = "outputCurrentMenuItem";
            // Napis.
            outputCurrentMenuItem.Text = Ui.ElectricalMenuOutputCurrent;
            // Zdarzenie.
            outputCurrentMenuItem.Click += outputCurrentMenuItem_Click;
            //
            // valueMenuItem: wartość
            //
            valueMenuItem.Name = "valueMenuItem";
            // Napis.
            valueMenuItem.Text = Ui.ElectricalMenuValue;
            // Zdarzenie.
            valueMenuItem.Click += valueMenuItem_Click;
            //
            // forcingMenuItem: wymuszenie
            //
            forcingMenuItem.Name = "forcingMenuItem";
            // Napis.
            forcingMenuItem.Text = Ui.ElectricalMenuForcing;
            // Zdarzenie.
            forcingMenuItem.Click += forcingMenuItem_Click;
            //
            // initialMenuItem: warunek początkowy
            //
            initialMenuItem.Name = "initialMenuItem";
            // Napis.
            initialMenuItem.Text = Ui.ElectricalMenuInitial;
            // Zdarzenie.
            initialMenuItem.Click += initialMenuItem_Click;
            //
            // partRotateMenuItem: obrót
            //
            partRotateMenuItem.Name = "partRotateMenuItem";
            // Napis.
            partRotateMenuItem.Text = Ui.ElectricalMenuRotate;
            // Zdarzenie.
            partRotateMenuItem.Click += partRotateMenuItem_Click;
            //
            // partDeleteMenuItem: usunięcie
            //
            partDeleteMenuItem.Name = "partDeleteMenuItem";
            // Napis.
            partDeleteMenuItem.Text = Ui.ElectricalMenuDelete;
            // Zdarzenie.
            partDeleteMenuItem.Click += partDeleteMenuItem_Click;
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
            // Menu elementu.
            partMenu.ResumeLayout(false);
            // Pasek elementów.
            toolsStrip.ResumeLayout(false);
            // Pasek elementów.
            toolsStrip.PerformLayout();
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
        // „Zapisz rozwiązanie jako PDF…”.
        private System.Windows.Forms.ToolStripMenuItem savePdfMenuItem;
        // „Obwód ze zdjęcia…”.
        private System.Windows.Forms.ToolStripMenuItem photoMenuItem;
        // Menu „Edycja”.
        private System.Windows.Forms.ToolStripMenuItem editMenu;
        // „cofnij”.
        private System.Windows.Forms.ToolStripMenuItem undoMenuItem;
        // „ponów”.
        private System.Windows.Forms.ToolStripMenuItem redoMenuItem;
        // „obróć”.
        private System.Windows.Forms.ToolStripMenuItem rotateMenuItem;
        // „usuń”.
        private System.Windows.Forms.ToolStripMenuItem deleteMenuItem;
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
        // Kreska w menu przykładów.
        private System.Windows.Forms.ToolStripSeparator examplesSeparator;
        // Obwód: RL: napięcie cewki.
        private System.Windows.Forms.ToolStripMenuItem example6MenuItem;
        // Obwód: RL: prąd w obwodzie.
        private System.Windows.Forms.ToolStripMenuItem example7MenuItem;
        // Obwód: RLC szeregowy: napięcie kondensatora.
        private System.Windows.Forms.ToolStripMenuItem example8MenuItem;
        // Obwód: RLC szeregowy: napięcie cewki.
        private System.Windows.Forms.ToolStripMenuItem example9MenuItem;
        // Obwód: RLC równoległy za rezystorem.
        private System.Windows.Forms.ToolStripMenuItem example10MenuItem;
        // Obwód: Źródło prądu i równoległe RC.
        private System.Windows.Forms.ToolStripMenuItem example11MenuItem;
        // Obwód: Dzielnik rezystorów z kondensatorem.
        private System.Windows.Forms.ToolStripMenuItem example12MenuItem;
        // Obwód: Drabinka RC dwóch ogniw.
        private System.Windows.Forms.ToolStripMenuItem example13MenuItem;
        // Obwód: Mostek RC: napięcie przekątnej.
        private System.Windows.Forms.ToolStripMenuItem example14MenuItem;
        // Obwód: RC z liczbami: skok jednostkowy.
        private System.Windows.Forms.ToolStripMenuItem example15MenuItem;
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
        // Pasek elementów.
        private System.Windows.Forms.ToolStrip toolsStrip;
        // Menu elementu.
        private System.Windows.Forms.ContextMenuStrip partMenu;
        // Menu elementu: napięcie wyjściowe.
        private System.Windows.Forms.ToolStripMenuItem outputVoltageMenuItem;
        // Menu elementu: prąd wyjściowy.
        private System.Windows.Forms.ToolStripMenuItem outputCurrentMenuItem;
        // Menu elementu: wartość.
        private System.Windows.Forms.ToolStripMenuItem valueMenuItem;
        // Menu elementu: wymuszenie.
        private System.Windows.Forms.ToolStripMenuItem forcingMenuItem;
        // Menu elementu: warunek początkowy.
        private System.Windows.Forms.ToolStripMenuItem initialMenuItem;
        // Menu elementu: obrót.
        private System.Windows.Forms.ToolStripMenuItem partRotateMenuItem;
        // Menu elementu: usunięcie.
        private System.Windows.Forms.ToolStripMenuItem partDeleteMenuItem;
        // Narzędzie: zaznaczanie.
        private System.Windows.Forms.ToolStripButton selectToolButton;
        // Narzędzie: rezystor.
        private System.Windows.Forms.ToolStripButton resistorToolButton;
        // Narzędzie: cewka.
        private System.Windows.Forms.ToolStripButton inductorToolButton;
        // Narzędzie: kondensator.
        private System.Windows.Forms.ToolStripButton capacitorToolButton;
        // Narzędzie: źródło napięcia.
        private System.Windows.Forms.ToolStripButton voltageSourceToolButton;
        // Narzędzie: źródło prądu.
        private System.Windows.Forms.ToolStripButton currentSourceToolButton;
        // Narzędzie: masa.
        private System.Windows.Forms.ToolStripButton groundToolButton;
        // Narzędzie: przewód.
        private System.Windows.Forms.ToolStripButton wireToolButton;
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
