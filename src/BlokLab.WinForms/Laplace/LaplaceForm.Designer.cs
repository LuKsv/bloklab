namespace BlokLab.WinForms.Laplace
{
    partial class LaplaceForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        // Tworzy kontrolki okna i ustawia ich właściwości (kod w kształcie projektanta Visual Studio).
        private void InitializeComponent()
        {
            // Tworzymy kontrolki okna.
            fileMenu = new System.Windows.Forms.ToolStripMenuItem();
            changeSectionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            settingsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editMenu = new System.Windows.Forms.ToolStripMenuItem();
            undoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            redoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editSeparator = new System.Windows.Forms.ToolStripSeparator();
            clearMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Wykres rozwiązania”.
            plotMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Rozwiąż metodą klasyczną”.
            classicalMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Wklej zestaw zadań” (LDZ-015).
            pasteSetMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Zadania z obrazu…” (LDZ-025).
            photoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycje plików zadań (LDZ-017): nowe, otwórz.
            newTaskMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            openTaskMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Zapisz, zapisz jako.
            saveTaskMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            saveTaskAsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Ostatnio otwierane i kreska.
            recentTaskMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            taskFileSeparator = new System.Windows.Forms.ToolStripSeparator();
            // Nagłówek listy zestawu.
            setLabel = new System.Windows.Forms.Label();
            // Lista zadań zestawu.
            setList = new System.Windows.Forms.ListBox();
            // Przycisk „Rozwiąż wszystkie”.
            solveAllButton = new System.Windows.Forms.Button();
            taskMenu = new System.Windows.Forms.ToolStripMenuItem();
            solveMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Ćwiczenia (LDZ-022) i kreska przed nimi.
            practiceSeparator = new System.Windows.Forms.ToolStripSeparator();
            practiceMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            aboutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            projectMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Dalsze kontrolki okna.
            savePdfMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Zapisz PDF: tylko wyniki…” (LDZ-018).
            savePdfResultsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Podgląd wydruku…” (LDZ-019).
            printPreviewMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Kopiowanie rozwiązania: kreska i trzy pozycje (LDZ-019).
            copySeparator = new System.Windows.Forms.ToolStripSeparator();
            copySolutionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyLatexMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyPlotMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            printMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyResultMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            fileSeparator = new System.Windows.Forms.ToolStripSeparator();
            cutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            pasteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            selectAllMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            shortcutsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Jak zapisywać zadania” (LDZ-026).
            notationMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            tableMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Pozycja „Teoria” i dalsze pozycje menu.
            theoryMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            reportProblemMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpSeparator = new System.Windows.Forms.ToolStripSeparator();
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            // Przełącznik szczegółowości kroków i jego trzy poziomy (LDZ-020).
            detailDropDown = new System.Windows.Forms.ToolStripDropDownButton();
            detailBriefMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            detailNormalMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            detailDetailedMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            theoryDropDown = new System.Windows.Forms.ToolStripDropDownButton();
            theoryIntroMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            theorySeparator = new System.Windows.Forms.ToolStripSeparator();
            theoryFormulasMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            theoryExplainedMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            theoryDerivationsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            theoryFullMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Przykłady z plików wzorcowych (LDZ-016).
            exampleSetMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleSetSeparator = new System.Windows.Forms.ToolStripSeparator();
            exampleOriginalsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleFirstOrderMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleSecondOrderMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleSystemsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleDelaysMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleGroupsSeparator = new System.Windows.Forms.ToolStripSeparator();
            example3MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            example4MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Dalsze kontrolki okna.
            example5MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            example6MenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleForcedMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleThirdMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleRlMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleOscillatorMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exampleInertiaMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            examplesSeparator = new System.Windows.Forms.ToolStripSeparator();
            examplesMenu = new System.Windows.Forms.ToolStripMenuItem();
            // Menu „Widok” z podmenu „Postać wyniku” (LDZ-021).
            viewMenu = new System.Windows.Forms.ToolStripMenuItem();
            resultFormMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Kreska i widok „Zeszyt” / „Karty kroków” (LDZ-037).
            notebookSeparator = new System.Windows.Forms.ToolStripSeparator();
            notebookMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            cardsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Postać dla biegunów zespolonych (jedyna, D28) i kreska.
            complexFormMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            resultFormSeparator = new System.Windows.Forms.ToolStripSeparator();
            // Ułamki zwykłe i dziesiętne, kreska.
            fractionsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            decimalsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            resultDomainSeparator = new System.Windows.Forms.ToolStripSeparator();
            // Dopisek: brak, 1(t), t ≥ 0.
            plainResultMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            stepResultMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            positiveTimeMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            toolTip = new System.Windows.Forms.ToolTip();
            toolboxPanel = new System.Windows.Forms.FlowLayoutPanel();
            fractionButton = new System.Windows.Forms.Button();
            powerButton = new System.Windows.Forms.Button();
            expButton = new System.Windows.Forms.Button();
            // Dalsze kontrolki okna.
            sinButton = new System.Windows.Forms.Button();
            cosButton = new System.Windows.Forms.Button();
            sinhButton = new System.Windows.Forms.Button();
            coshButton = new System.Windows.Forms.Button();
            parenthesesButton = new System.Windows.Forms.Button();
            stepButton = new System.Windows.Forms.Button();
            // Przyciski symboli dodane w LDZ-005.
            derivativeButton = new System.Windows.Forms.Button();
            deltaButton = new System.Windows.Forms.Button();
            timeButton = new System.Windows.Forms.Button();
            sButton = new System.Windows.Forms.Button();
            zeroPlusButton = new System.Windows.Forms.Button();
            sqrtButton = new System.Windows.Forms.Button();
            firstButton = new System.Windows.Forms.Button();
            secondButton = new System.Windows.Forms.Button();
            thirdButton = new System.Windows.Forms.Button();
            functionButton = new System.Windows.Forms.Button();
            omegaButton = new System.Windows.Forms.Button();
            alphaButton = new System.Windows.Forms.Button();
            tauButton = new System.Windows.Forms.Button();
            greekButton = new System.Windows.Forms.Button();
            // Dalsze kontrolki okna.
            variablesLabel = new System.Windows.Forms.Label();
            equationLabel = new System.Windows.Forms.Label();
            equationEditor = new BlokLab.WinForms.Formulas.EquationEditor();
            syntaxLabel = new System.Windows.Forms.Label();
            previewLabel = new System.Windows.Forms.Label();
            previewView = new BlokLab.WinForms.Formulas.MathView();
            // Podgląd układu równań (LDZ-036).
            systemPreviewPanel = new BlokLab.WinForms.Controls.StackPanel();
            resultBar = new System.Windows.Forms.Panel();
            resultView = new BlokLab.WinForms.Formulas.MathView();
            copyResultButton = new System.Windows.Forms.Button();
            verifiedBadge = new System.Windows.Forms.Label();
            problemLabel = new System.Windows.Forms.Label();
            conditionsLabel = new System.Windows.Forms.Label();
            conditionsPanel = new System.Windows.Forms.FlowLayoutPanel();
            conditionsEmptyLabel = new System.Windows.Forms.Label();
            solveActionButton = new System.Windows.Forms.Button();
            // Dalsze kontrolki okna.
            solveBar = new System.Windows.Forms.Panel();
            solutionLabel = new System.Windows.Forms.Label();
            resultsPanel = new System.Windows.Forms.Panel();
            solutionEmptyLabel = new System.Windows.Forms.Label();
            // Odnośnik do przykładu w pustym oknie (LDZ-016).
            solutionExampleLink = new System.Windows.Forms.LinkLabel();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            menuStrip.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            toolboxPanel.SuspendLayout();
            canvasArea.SuspendLayout();
            conditionsPanel.SuspendLayout();
            resultsPanel.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip: menu okna (pole z okna bazowego SectionShell)
            //
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, viewMenu, examplesMenu, taskMenu, helpMenu });
            //
            // fileMenu: pozycja menu „Plik”
            //
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { newTaskMenuItem, openTaskMenuItem, saveTaskMenuItem, saveTaskAsMenuItem, recentTaskMenuItem, photoMenuItem, taskFileSeparator, savePdfMenuItem, savePdfResultsMenuItem, printMenuItem, printPreviewMenuItem, copyResultMenuItem, fileSeparator, settingsMenuItem, changeSectionMenuItem, exitMenuItem });
            fileMenu.Name = "fileMenu";
            fileMenu.Text = Ui.MenuFile;
            //
            // settingsMenuItem: pozycja menu „Ustawienia”
            //
            settingsMenuItem.Name = "settingsMenuItem";
            settingsMenuItem.Text = Ui.MenuSettings;
            settingsMenuItem.Click += settingsMenuItem_Click;
            //
            // changeSectionMenuItem: pozycja menu „Zmień dział…”
            //
            changeSectionMenuItem.Name = "changeSectionMenuItem";
            changeSectionMenuItem.Text = Ui.MenuChangeSection;
            changeSectionMenuItem.Click += changeSectionMenuItem_Click;
            //
            // exitMenuItem: pozycja menu „Zakończ”
            //
            exitMenuItem.Name = "exitMenuItem";
            exitMenuItem.Text = Ui.MenuExit;
            exitMenuItem.Click += exitMenuItem_Click;
            //
            // editMenu: pozycja menu „Edycja”
            //
            editMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { undoMenuItem, redoMenuItem, editSeparator, cutMenuItem, copyMenuItem, pasteMenuItem, selectAllMenuItem, copySeparator, copySolutionMenuItem, copyLatexMenuItem, copyPlotMenuItem });
            editMenu.Name = "editMenu";
            editMenu.Text = Ui.MenuEdit;
            //
            // undoMenuItem: pozycja menu „Cofnij”
            //
            undoMenuItem.Name = "undoMenuItem";
            undoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z;
            undoMenuItem.Text = Ui.ShortcutUndo;
            undoMenuItem.Click += undoMenuItem_Click;
            //
            // redoMenuItem: pozycja menu „Ponów”
            //
            redoMenuItem.Name = "redoMenuItem";
            redoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y;
            redoMenuItem.Text = Ui.ShortcutRedo;
            redoMenuItem.Click += redoMenuItem_Click;
            //
            // editSeparator: kreska oddzielająca
            //
            editSeparator.Name = "editSeparator";
            //
            // practiceSeparator: kreska przed ćwiczeniami
            //
            practiceSeparator.Name = "practiceSeparator";
            //
            // practiceMenuItem: pozycja menu „Ćwiczenia…” (okno ćwiczeń)
            //
            practiceMenuItem.Name = "practiceMenuItem";
            practiceMenuItem.Text = Ui.LaplaceMenuPractice;
            practiceMenuItem.Click += practiceMenuItem_Click;
            //
            // clearMenuItem: pozycja menu „Wyczyść zadanie”
            //
            clearMenuItem.Name = "clearMenuItem";
            clearMenuItem.Text = Ui.LaplaceMenuClear;
            clearMenuItem.Click += clearMenuItem_Click;
            //
            // plotMenuItem: pozycja menu „Wykres rozwiązania” (F4)
            //
            plotMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F4;
            plotMenuItem.Name = "plotMenuItem";
            plotMenuItem.Text = Ui.SolutionPlotTitle;
            plotMenuItem.Click += plotMenuItem_Click;
            //
            // classicalMenuItem: pozycja menu „Rozwiąż metodą klasyczną” (Shift+F5)
            //
            classicalMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F5;
            classicalMenuItem.Name = "classicalMenuItem";
            classicalMenuItem.Text = Ui.LaplaceSolveClassical;
            classicalMenuItem.Click += classicalMenuItem_Click;
            //
            // pasteSetMenuItem: pozycja menu „Wklej zestaw zadań” (Ctrl+Shift+V)
            //
            pasteSetMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.V;
            // Nazwa pozycji.
            pasteSetMenuItem.Name = "pasteSetMenuItem";
            // Napis pozycji.
            pasteSetMenuItem.Text = Ui.LaplacePasteSet;
            // Kliknięcie wkleja zestaw.
            pasteSetMenuItem.Click += pasteSetMenuItem_Click;
            //
            // newTaskMenuItem: pozycja menu „Nowe zadania” (Ctrl+N)
            //
            newTaskMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N;
            // Nazwa i napis pozycji.
            newTaskMenuItem.Name = "newTaskMenuItem";
            newTaskMenuItem.Text = Ui.LaplaceMenuNew;
            // Kliknięcie: nowe zadania.
            newTaskMenuItem.Click += newTaskMenuItem_Click;
            //
            // openTaskMenuItem: pozycja menu „Otwórz zadania…” (Ctrl+O)
            //
            openTaskMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O;
            // Nazwa i napis pozycji.
            openTaskMenuItem.Name = "openTaskMenuItem";
            openTaskMenuItem.Text = Ui.LaplaceMenuOpen;
            // Kliknięcie: wybór pliku.
            openTaskMenuItem.Click += openTaskMenuItem_Click;
            //
            // saveTaskMenuItem: pozycja menu „Zapisz zadania” (Ctrl+S)
            //
            saveTaskMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S;
            // Nazwa i napis pozycji.
            saveTaskMenuItem.Name = "saveTaskMenuItem";
            saveTaskMenuItem.Text = Ui.LaplaceMenuSave;
            // Kliknięcie: zapis.
            saveTaskMenuItem.Click += saveTaskMenuItem_Click;
            //
            // saveTaskAsMenuItem: pozycja menu „Zapisz zadania jako…” (Ctrl+Shift+S)
            //
            saveTaskAsMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.S;
            // Nazwa i napis pozycji.
            saveTaskAsMenuItem.Name = "saveTaskAsMenuItem";
            saveTaskAsMenuItem.Text = Ui.LaplaceMenuSaveAs;
            // Kliknięcie: zapis pod nową nazwą.
            saveTaskAsMenuItem.Click += saveTaskAsMenuItem_Click;
            //
            // recentTaskMenuItem: podmenu „Ostatnio otwierane” (pozycje dopisuje kod)
            //
            recentTaskMenuItem.Name = "recentTaskMenuItem";
            // Napis podmenu.
            recentTaskMenuItem.Text = Ui.MenuRecent;
            //
            // photoMenuItem: pozycja menu „Zadania z obrazu…” (Ctrl+Shift+O)
            //
            photoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.O;
            // Nazwa i napis pozycji.
            photoMenuItem.Name = "photoMenuItem";
            photoMenuItem.Text = Ui.LaplacePhotoMenu;
            // Kliknięcie: okno zdjęcia.
            photoMenuItem.Click += photoMenuItem_Click;
            //
            // taskFileSeparator: kreska po pozycjach plików
            //
            taskFileSeparator.Name = "taskFileSeparator";
            //
            // setLabel: etykieta „Zestaw zadań”
            //
            setLabel.AccessibleName = Ui.LaplaceSetLabel;
            // Przy górnej krawędzi.
            setLabel.Dock = System.Windows.Forms.DockStyle.Top;
            // Czcionka nagłówka.
            setLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            // Nazwa kontrolki.
            setLabel.Name = "setLabel";
            // Wymiary.
            setLabel.Size = new System.Drawing.Size(200, 28);
            // Napis.
            setLabel.Text = Ui.LaplaceSetLabel;
            //
            // setList: lista „Zestaw zadań” (numer, rodzaj, stan); strzałki przechodzą między zadaniami
            //
            setList.AccessibleName = Ui.LaplaceSetLabel;
            // Wypełnia panel.
            setList.Dock = System.Windows.Forms.DockStyle.Fill;
            // Bez dopasowania do wysokości wiersza.
            setList.IntegralHeight = false;
            // Nazwa kontrolki.
            setList.Name = "setList";
            // Wymiary.
            setList.Size = new System.Drawing.Size(200, 300);
            // Kolejność klawisza Tab.
            setList.TabIndex = 0;
            // Wybór zadania otwiera je.
            setList.SelectedIndexChanged += setList_SelectedIndexChanged;
            //
            // solveAllButton: przycisk „Rozwiąż wszystkie”
            //
            solveAllButton.AccessibleName = Ui.LaplaceSolveAll;
            // Przy dolnej krawędzi.
            solveAllButton.Dock = System.Windows.Forms.DockStyle.Bottom;
            // Nazwa kontrolki.
            solveAllButton.Name = "solveAllButton";
            // Wymiary.
            solveAllButton.Size = new System.Drawing.Size(200, 36);
            // Kolejność klawisza Tab.
            solveAllButton.TabIndex = 1;
            // Napis.
            solveAllButton.Text = Ui.LaplaceSolveAll;
            // Wygląd systemowy.
            solveAllButton.UseVisualStyleBackColor = true;
            // Kliknięcie rozwiązuje cały zestaw.
            solveAllButton.Click += solveAllButton_Click;
            //
            // body.Panel1: lista zestawu po lewej (zwinięta, dopóki nie ma zestawu)
            //
            body.Panel1.Controls.Add(setList);
            // Przycisk pod listą.
            body.Panel1.Controls.Add(solveAllButton);
            // Nagłówek nad listą.
            body.Panel1.Controls.Add(setLabel);
            //
            // viewMenu: pozycja menu „Widok”
            //
            viewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { resultFormMenuItem, notebookSeparator, notebookMenuItem, cardsMenuItem });
            // Nazwa i napis.
            viewMenu.Name = "viewMenu";
            viewMenu.Text = Ui.MenuView;
            //
            // notebookSeparator, notebookMenuItem, cardsMenuItem: widok rozwiązania
            //
            notebookSeparator.Name = "notebookSeparator";
            notebookMenuItem.Name = "notebookMenuItem";
            notebookMenuItem.Text = Ui.LaplaceMenuNotebook;
            // Kliknięcie wybiera widok.
            notebookMenuItem.Click += notebookMenuItem_Click;
            cardsMenuItem.Name = "cardsMenuItem";
            // Domyślnie karty kroków.
            cardsMenuItem.Checked = true;
            cardsMenuItem.Text = Ui.LaplaceMenuCards;
            // Kliknięcie wybiera widok.
            cardsMenuItem.Click += notebookMenuItem_Click;
            //
            // resultFormMenuItem: podmenu „Postać wyniku”
            //
            resultFormMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { complexFormMenuItem, resultFormSeparator, fractionsMenuItem, decimalsMenuItem, resultDomainSeparator, plainResultMenuItem, stepResultMenuItem, positiveTimeMenuItem });
            // Nazwa i napis.
            resultFormMenuItem.Name = "resultFormMenuItem";
            resultFormMenuItem.Text = Ui.LaplaceMenuResultForm;
            //
            // complexFormMenuItem: postać e^(σt)(A cos ωt + B sin ωt), zawsze zaznaczona (D28)
            //
            complexFormMenuItem.Checked = true;
            // Nie do zmiany.
            complexFormMenuItem.Enabled = false;
            // Nazwa i napis.
            complexFormMenuItem.Name = "complexFormMenuItem";
            complexFormMenuItem.Text = Ui.LaplaceResultComplexForm;
            //
            // resultFormSeparator, resultDomainSeparator: kreski między grupami
            //
            resultFormSeparator.Name = "resultFormSeparator";
            resultDomainSeparator.Name = "resultDomainSeparator";
            //
            // fractionsMenuItem: „Ułamki zwykłe”
            //
            fractionsMenuItem.Name = "fractionsMenuItem";
            // Napis i kliknięcie.
            fractionsMenuItem.Text = Ui.LaplaceResultFractions;
            fractionsMenuItem.Click += resultFormMenuItem_Click;
            //
            // decimalsMenuItem: „Ułamki dziesiętne”
            //
            decimalsMenuItem.Name = "decimalsMenuItem";
            // Napis i kliknięcie.
            decimalsMenuItem.Text = Ui.LaplaceResultDecimals;
            decimalsMenuItem.Click += resultFormMenuItem_Click;
            //
            // plainResultMenuItem: „Bez dopisku”
            //
            plainResultMenuItem.Name = "plainResultMenuItem";
            // Napis i kliknięcie.
            plainResultMenuItem.Text = Ui.LaplaceResultPlain;
            plainResultMenuItem.Click += resultFormMenuItem_Click;
            //
            // stepResultMenuItem: „Z 1(t)”
            //
            stepResultMenuItem.Name = "stepResultMenuItem";
            // Napis i kliknięcie.
            stepResultMenuItem.Text = Ui.LaplaceResultWithStep;
            stepResultMenuItem.Click += resultFormMenuItem_Click;
            //
            // positiveTimeMenuItem: „Dla t ≥ 0”
            //
            positiveTimeMenuItem.Name = "positiveTimeMenuItem";
            // Napis i kliknięcie.
            positiveTimeMenuItem.Text = Ui.LaplaceResultPositiveTime;
            positiveTimeMenuItem.Click += resultFormMenuItem_Click;
            //
            // examplesMenu: pozycja menu „Przykłady”
            //
            examplesMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { exampleSetMenuItem, exampleSetSeparator, exampleOriginalsMenuItem, exampleFirstOrderMenuItem, exampleSecondOrderMenuItem, exampleSystemsMenuItem, exampleDelaysMenuItem, exampleGroupsSeparator, example3MenuItem, example4MenuItem, example5MenuItem, example6MenuItem, exampleForcedMenuItem, exampleThirdMenuItem, examplesSeparator, exampleRlMenuItem, exampleOscillatorMenuItem, exampleInertiaMenuItem });
            examplesMenu.Name = "examplesMenu";
            examplesMenu.Text = Ui.LaplaceMenuExamples;
            //
            // exampleSetMenuItem: pozycja menu „Zestaw 1 (z zajęć)”
            //
            exampleSetMenuItem.Name = "exampleSetMenuItem";
            exampleSetMenuItem.Text = Ui.LaplaceExampleSet;
            exampleSetMenuItem.Click += exampleSetMenuItem_Click;
            //
            // exampleSetSeparator: kreska oddzielająca
            //
            exampleSetSeparator.Name = "exampleSetSeparator";
            //
            // exampleOriginalsMenuItem: podmenu „Oryginały F(s) → f(t)” (zadania z plików wzorcowych)
            //
            exampleOriginalsMenuItem.Name = "exampleOriginalsMenuItem";
            exampleOriginalsMenuItem.Text = Ui.LaplaceExampleOriginals;
            //
            // exampleFirstOrderMenuItem: podmenu „Równania 1. rzędu”
            //
            exampleFirstOrderMenuItem.Name = "exampleFirstOrderMenuItem";
            exampleFirstOrderMenuItem.Text = Ui.LaplaceExampleFirstOrder;
            //
            // exampleSecondOrderMenuItem: podmenu „Równania 2. rzędu i wyższych”
            //
            exampleSecondOrderMenuItem.Name = "exampleSecondOrderMenuItem";
            exampleSecondOrderMenuItem.Text = Ui.LaplaceExampleSecondOrder;
            //
            // exampleSystemsMenuItem: podmenu „Układy równań”
            //
            exampleSystemsMenuItem.Name = "exampleSystemsMenuItem";
            exampleSystemsMenuItem.Text = Ui.LaplaceExampleSystems;
            //
            // exampleDelaysMenuItem: podmenu „Opóźnienia”
            //
            exampleDelaysMenuItem.Name = "exampleDelaysMenuItem";
            exampleDelaysMenuItem.Text = Ui.LaplaceExampleDelays;
            //
            // exampleGroupsSeparator: kreska oddzielająca
            //
            exampleGroupsSeparator.Name = "exampleGroupsSeparator";
            //
            // example3MenuItem: pozycja menu „Zad. 3:  ½(z′ + z) = e^(−t)”
            //
            example3MenuItem.Name = "example3MenuItem";
            example3MenuItem.Text = Ui.LaplaceExample3;
            example3MenuItem.Click += exampleMenuItem_Click;
            //
            // example4MenuItem: pozycja menu „Zad. 4:  3x′ + e^(−t) + x = 4”
            //
            example4MenuItem.Name = "example4MenuItem";
            example4MenuItem.Text = Ui.LaplaceExample4;
            example4MenuItem.Click += exampleMenuItem_Click;
            //
            // example5MenuItem: pozycja menu „Zad. 5:  v″ + 4v′ + 4v = 0”
            //
            example5MenuItem.Name = "example5MenuItem";
            example5MenuItem.Text = Ui.LaplaceExample5;
            example5MenuItem.Click += exampleMenuItem_Click;
            //
            // example6MenuItem: pozycja menu „Zad. 6:  y″ + 4y′ + 13y = 0”
            //
            example6MenuItem.Name = "example6MenuItem";
            example6MenuItem.Text = Ui.LaplaceExample6;
            example6MenuItem.Click += exampleMenuItem_Click;
            //
            // exampleForcedMenuItem: pozycja menu „Ze skokiem:  x″ + 3x′ + 2x = 1(t)”
            //
            exampleForcedMenuItem.Name = "exampleForcedMenuItem";
            exampleForcedMenuItem.Text = Ui.LaplaceExampleForced;
            exampleForcedMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleThirdMenuItem: pozycja menu „Rzędu 3:  x‴ + 6x″ + 11x′ + 6x = 6”
            //
            exampleThirdMenuItem.Name = "exampleThirdMenuItem";
            exampleThirdMenuItem.Text = Ui.LaplaceExampleThird;
            exampleThirdMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleRlMenuItem: pozycja menu „Obwód RL:  L i′ + R i = E”
            //
            exampleRlMenuItem.Name = "exampleRlMenuItem";
            exampleRlMenuItem.Text = Ui.LaplaceExampleRl;
            exampleRlMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleOscillatorMenuItem: pozycja menu „Oscylator:  x″ + ω²x = 0”
            //
            exampleOscillatorMenuItem.Name = "exampleOscillatorMenuItem";
            exampleOscillatorMenuItem.Text = Ui.LaplaceExampleOscillator;
            exampleOscillatorMenuItem.Click += exampleMenuItem_Click;
            //
            // exampleInertiaMenuItem: pozycja menu „Człon inercyjny:  T y′ + y = K·1(t)”
            //
            exampleInertiaMenuItem.Name = "exampleInertiaMenuItem";
            exampleInertiaMenuItem.Text = Ui.LaplaceExampleInertia;
            exampleInertiaMenuItem.Click += exampleMenuItem_Click;
            //
            // examplesSeparator: kreska oddzielająca
            //
            examplesSeparator.Name = "examplesSeparator";
            //
            // taskMenu: pozycja menu „Zadanie”
            //
            taskMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { solveMenuItem, classicalMenuItem, plotMenuItem, pasteSetMenuItem, clearMenuItem, practiceSeparator, practiceMenuItem });
            taskMenu.Name = "taskMenu";
            taskMenu.Text = Ui.LaplaceMenuTask;
            //
            // solveMenuItem: pozycja menu „Rozwiąż”
            //
            solveMenuItem.Name = "solveMenuItem";
            solveMenuItem.ShortcutKeyDisplayString = "Enter, F5";
            solveMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F5;
            solveMenuItem.Text = Ui.LaplaceSolve;
            solveMenuItem.Click += solve_Click;
            //
            // helpMenu: pozycja menu „Pomoc”
            //
            helpMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { shortcutsMenuItem, notationMenuItem, tableMenuItem, theoryMenuItem, reportProblemMenuItem, helpSeparator, aboutMenuItem, projectMenuItem });
            helpMenu.Name = "helpMenu";
            //
            // notationMenuItem: pozycja menu „Jak zapisywać zadania”
            //
            notationMenuItem.Name = "notationMenuItem";
            // Napis i kliknięcie: okno z tabelą zapisu.
            notationMenuItem.Text = Ui.LaplaceMenuNotation;
            notationMenuItem.Click += notationMenuItem_Click;
            helpMenu.Text = Ui.MenuHelpWindows;
            //
            // savePdfMenuItem: pozycja menu „Zapisz rozwiązanie jako PDF…”
            //
            savePdfMenuItem.Name = "savePdfMenuItem";
            // Napis pozycji.
            savePdfMenuItem.Text = Ui.MenuSavePdf;
            // Kliknięcie: PDF z pełnym rozwiązaniem (LDZ-018).
            savePdfMenuItem.Click += savePdfMenuItem_Click;
            //
            // savePdfResultsMenuItem: pozycja menu „Zapisz PDF: tylko wyniki…”
            //
            savePdfResultsMenuItem.Name = "savePdfResultsMenuItem";
            // Napis pozycji.
            savePdfResultsMenuItem.Text = Ui.LaplaceMenuSavePdfResults;
            // Kliknięcie: ściąga z wynikami.
            savePdfResultsMenuItem.Click += savePdfResultsMenuItem_Click;
            //
            // printMenuItem: pozycja menu „Drukuj…”
            //
            printMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P;
            // Nazwa pozycji.
            printMenuItem.Name = "printMenuItem";
            // Napis i kliknięcie: wydruk zadań (LDZ-019).
            printMenuItem.Text = Ui.MenuPrint;
            printMenuItem.Click += printMenuItem_Click;
            //
            // printPreviewMenuItem: pozycja menu „Podgląd wydruku…”
            //
            printPreviewMenuItem.Name = "printPreviewMenuItem";
            // Napis i kliknięcie: podgląd wydruku.
            printPreviewMenuItem.Text = Ui.MenuPrintPreview;
            printPreviewMenuItem.Click += printPreviewMenuItem_Click;
            //
            // copySeparator: kreska przed kopiowaniem rozwiązania
            //
            copySeparator.Name = "copySeparator";
            //
            // copySolutionMenuItem: pozycja menu „Kopiuj rozwiązanie”
            //
            copySolutionMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.C;
            // Nazwa pozycji.
            copySolutionMenuItem.Name = "copySolutionMenuItem";
            // Napis i kliknięcie: tekst i MathML do schowka.
            copySolutionMenuItem.Text = Ui.LaplaceMenuCopySolution;
            copySolutionMenuItem.Click += copySolutionMenuItem_Click;
            //
            // copyLatexMenuItem: pozycja menu „Kopiuj rozwiązanie jako LaTeX”
            //
            copyLatexMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.L;
            // Nazwa pozycji.
            copyLatexMenuItem.Name = "copyLatexMenuItem";
            // Napis i kliknięcie: LaTeX do schowka.
            copyLatexMenuItem.Text = Ui.LaplaceMenuCopyLatex;
            copyLatexMenuItem.Click += copyLatexMenuItem_Click;
            //
            // copyPlotMenuItem: pozycja menu „Kopiuj wykres”
            //
            copyPlotMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.G;
            // Nazwa pozycji.
            copyPlotMenuItem.Name = "copyPlotMenuItem";
            // Napis i kliknięcie: obraz wykresu do schowka.
            copyPlotMenuItem.Text = Ui.LaplaceMenuCopyPlot;
            copyPlotMenuItem.Click += copyPlotMenuItem_Click;
            //
            // copyResultMenuItem: pozycja menu „Kopiuj wynik”
            //
            copyResultMenuItem.Name = "copyResultMenuItem";
            copyResultMenuItem.Text = Ui.LaplaceMenuCopyResult;
            copyResultMenuItem.Click += copyResultMenuItem_Click;
            //
            // fileSeparator: kreska oddzielająca
            //
            fileSeparator.Name = "fileSeparator";
            //
            // cutMenuItem: pozycja menu „Wytnij”
            //
            cutMenuItem.ShortcutKeyDisplayString = "Ctrl+X";
            cutMenuItem.Name = "cutMenuItem";
            cutMenuItem.Text = Ui.EquationMenuCut;
            cutMenuItem.Click += cutMenuItem_Click;
            //
            // copyMenuItem: pozycja menu „Kopiuj”
            //
            copyMenuItem.ShortcutKeyDisplayString = "Ctrl+C";
            copyMenuItem.Name = "copyMenuItem";
            copyMenuItem.Text = Ui.ShortcutCopy;
            copyMenuItem.Click += copyMenuItem_Click;
            //
            // pasteMenuItem: pozycja menu „Wklej”
            //
            pasteMenuItem.ShortcutKeyDisplayString = "Ctrl+V";
            pasteMenuItem.Name = "pasteMenuItem";
            pasteMenuItem.Text = Ui.ShortcutPaste;
            pasteMenuItem.Click += pasteMenuItem_Click;
            //
            // selectAllMenuItem: pozycja menu „Zaznacz wszystko”
            //
            selectAllMenuItem.ShortcutKeyDisplayString = "Ctrl+A";
            selectAllMenuItem.Name = "selectAllMenuItem";
            selectAllMenuItem.Text = Ui.EquationMenuSelectAll;
            selectAllMenuItem.Click += selectAllMenuItem_Click;
            //
            // shortcutsMenuItem: pozycja menu „Skróty klawiszowe”
            //
            shortcutsMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F1;
            shortcutsMenuItem.Name = "shortcutsMenuItem";
            shortcutsMenuItem.Text = Ui.LaplaceMenuShortcuts;
            shortcutsMenuItem.Click += shortcutsMenuItem_Click;
            //
            // tableMenuItem: pozycja menu „Tablica transformat” (F2)
            //
            tableMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F2;
            tableMenuItem.Name = "tableMenuItem";
            tableMenuItem.Text = Ui.LaplaceMenuTable;
            tableMenuItem.Click += tableMenuItem_Click;
            //
            // theoryMenuItem: pozycja menu „Teoria transformaty Laplace’a” (F3)
            //
            theoryMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F3;
            theoryMenuItem.Name = "theoryMenuItem";
            theoryMenuItem.Text = Ui.TheoryTitle;
            theoryMenuItem.Click += theoryMenuItem_Click;
            //
            // reportProblemMenuItem: pozycja menu „Zgłoś problem…”
            //
            reportProblemMenuItem.Name = "reportProblemMenuItem";
            reportProblemMenuItem.Text = Ui.MenuReportProblem;
            reportProblemMenuItem.Click += reportProblemMenuItem_Click;
            //
            // helpSeparator: kreska oddzielająca
            //
            helpSeparator.Name = "helpSeparator";
            //
            // aboutMenuItem: pozycja menu „O dziale”
            //
            aboutMenuItem.Name = "aboutMenuItem";
            aboutMenuItem.Text = Ui.LaplaceMenuAbout;
            aboutMenuItem.Click += aboutMenuItem_Click;
            //
            // projectMenuItem: pozycja menu „O projekcie”
            //
            projectMenuItem.Name = "projectMenuItem";
            projectMenuItem.Text = Ui.MenuAbout;
            projectMenuItem.Click += projectMenuItem_Click;
            //
            // toolStrip: pasek narzędzi (pole z okna bazowego SectionShell)
            //
            toolStrip.Visible = false;
            //
            // statusStrip: pasek stanu (pole z okna bazowego SectionShell)
            //
            statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { statusLabel, detailDropDown, theoryDropDown });
            //
            // detailDropDown: przełącznik „Kroki: Jak na zajęciach” z prawej strony paska stanu
            //
            detailDropDown.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            // Trzy poziomy.
            detailDropDown.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { detailBriefMenuItem, detailNormalMenuItem, detailDetailedMenuItem });
            // Nazwa i podpowiedź.
            detailDropDown.Name = "detailDropDown";
            detailDropDown.ToolTipText = Ui.LaplaceDetailHint;
            //
            // detailBriefMenuItem: poziom „Krótko”
            //
            detailBriefMenuItem.Name = "detailBriefMenuItem";
            // Napis i kliknięcie.
            detailBriefMenuItem.Text = Ui.LaplaceDetailBrief;
            detailBriefMenuItem.Click += detailMenuItem_Click;
            //
            // detailNormalMenuItem: poziom „Jak na zajęciach”
            //
            detailNormalMenuItem.Name = "detailNormalMenuItem";
            // Napis i kliknięcie.
            detailNormalMenuItem.Text = Ui.LaplaceDetailNormal;
            detailNormalMenuItem.Click += detailMenuItem_Click;
            //
            // detailDetailedMenuItem: poziom „Bardzo szczegółowo”
            //
            detailDetailedMenuItem.Name = "detailDetailedMenuItem";
            // Napis i kliknięcie.
            detailDetailedMenuItem.Text = Ui.LaplaceDetailDetailed;
            detailDetailedMenuItem.Click += detailMenuItem_Click;
            //
            // theoryDropDown: przełącznik „Wstęp: brak” z prawej strony paska stanu (LDZ-033)
            //
            theoryDropDown.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            // Pole wyboru i cztery poziomy.
            theoryDropDown.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { theoryIntroMenuItem, theorySeparator, theoryFormulasMenuItem, theoryExplainedMenuItem, theoryDerivationsMenuItem, theoryFullMenuItem });
            // Nazwa, napis i podpowiedź.
            theoryDropDown.Name = "theoryDropDown";
            theoryDropDown.Text = Ui.LaplaceTheoryOff;
            theoryDropDown.ToolTipText = Ui.LaplaceTheoryHint;
            //
            // theoryIntroMenuItem: pole wyboru „Dodaj wstęp teoretyczny”
            //
            theoryIntroMenuItem.Name = "theoryIntroMenuItem";
            // Napis i kliknięcie.
            theoryIntroMenuItem.Text = Ui.LaplaceTheoryIntro;
            theoryIntroMenuItem.Click += theoryIntroMenuItem_Click;
            //
            // theorySeparator: oddziela poziomy
            //
            theorySeparator.Name = "theorySeparator";
            //
            // theoryFormulasMenuItem: poziom „Same wzory”
            //
            theoryFormulasMenuItem.Name = "theoryFormulasMenuItem";
            // Napis i kliknięcie.
            theoryFormulasMenuItem.Text = Ui.LaplaceTheoryFormulas;
            theoryFormulasMenuItem.Click += theoryLevelMenuItem_Click;
            //
            // theoryExplainedMenuItem: poziom „Wzory z wyjaśnieniem”
            //
            theoryExplainedMenuItem.Name = "theoryExplainedMenuItem";
            // Napis, zaznaczenie i kliknięcie.
            theoryExplainedMenuItem.Text = Ui.LaplaceTheoryExplained;
            theoryExplainedMenuItem.Checked = true;
            theoryExplainedMenuItem.Click += theoryLevelMenuItem_Click;
            //
            // theoryDerivationsMenuItem: poziom „Z wyprowadzeniami”
            //
            theoryDerivationsMenuItem.Name = "theoryDerivationsMenuItem";
            // Napis i kliknięcie.
            theoryDerivationsMenuItem.Text = Ui.LaplaceTheoryDerivations;
            theoryDerivationsMenuItem.Click += theoryLevelMenuItem_Click;
            //
            // theoryFullMenuItem: poziom „Pełny”
            //
            theoryFullMenuItem.Name = "theoryFullMenuItem";
            // Napis i kliknięcie.
            theoryFullMenuItem.Text = Ui.LaplaceTheoryFull;
            theoryFullMenuItem.Click += theoryLevelMenuItem_Click;
            //
            // statusLabel: napis paska stanu „Wpisz równanie i warunki początkowe, potem Enter.”
            //
            statusLabel.Name = "statusLabel";
            statusLabel.Text = Ui.LaplaceStatusReady;
            //
            // body: podział okna na część lewą i prawą (pole z okna bazowego SectionShell)
            //
            body.Panel1Collapsed = true;
            body.SplitterDistance = 210;
            //
            // workspace: lewa część okna (pole z okna bazowego SectionShell)
            //
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.None;
            workspace.SplitterDistance = 480;
            //
            // canvasArea: obszar zadania (pole z okna bazowego SectionShell)
            //
            canvasArea.AutoScroll = true;
            // Kontrolki umieszczone w canvasArea.
            canvasArea.Controls.Add(conditionsPanel);
            canvasArea.Controls.Add(conditionsLabel);
            canvasArea.Controls.Add(problemLabel);
            canvasArea.Controls.Add(variablesLabel);
            canvasArea.Controls.Add(systemPreviewPanel);
            canvasArea.Controls.Add(previewView);
            canvasArea.Controls.Add(previewLabel);
            canvasArea.Controls.Add(syntaxLabel);
            canvasArea.Controls.Add(equationEditor);
            canvasArea.Controls.Add(toolboxPanel);
            canvasArea.Controls.Add(equationLabel);
            // Dalsze ustawienia canvasArea: położenie, rozmiar, napisy.
            canvasArea.Padding = new System.Windows.Forms.Padding(12);
            //
            // equationLabel: etykieta „Równanie różniczkowe”
            //
            equationLabel.AccessibleName = Ui.LaplaceEquationLabel;
            equationLabel.Dock = System.Windows.Forms.DockStyle.Top;
            equationLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            equationLabel.Name = "equationLabel";
            equationLabel.Size = new System.Drawing.Size(400, 28);
            equationLabel.TabIndex = 0;
            equationLabel.Text = Ui.LaplaceEquationLabel;
            //
            // toolboxPanel: panel układający kontrolki w rzędzie „Przybornik”
            //
            toolboxPanel.AccessibleName = Ui.LaplaceToolboxLabel;
            toolboxPanel.AccessibleRole = System.Windows.Forms.AccessibleRole.ToolBar;
            toolboxPanel.AutoSize = true;
            // Kontrolki umieszczone w toolboxPanel.
            toolboxPanel.Controls.Add(fractionButton);
            toolboxPanel.Controls.Add(powerButton);
            toolboxPanel.Controls.Add(expButton);
            toolboxPanel.Controls.Add(sinButton);
            toolboxPanel.Controls.Add(cosButton);
            toolboxPanel.Controls.Add(sinhButton);
            toolboxPanel.Controls.Add(coshButton);
            toolboxPanel.Controls.Add(parenthesesButton);
            toolboxPanel.Controls.Add(stepButton);
            toolboxPanel.Controls.Add(deltaButton);
            toolboxPanel.Controls.Add(timeButton);
            toolboxPanel.Controls.Add(sButton);
            toolboxPanel.Controls.Add(zeroPlusButton);
            toolboxPanel.Controls.Add(sqrtButton);
            toolboxPanel.Controls.Add(firstButton);
            // Pochodne niewiadomej i zapis Leibniza.
            toolboxPanel.Controls.Add(secondButton);
            toolboxPanel.Controls.Add(thirdButton);
            toolboxPanel.Controls.Add(derivativeButton);
            // Dalsze kontrolki w tym samym miejscu.
            toolboxPanel.Controls.Add(functionButton);
            toolboxPanel.Controls.Add(omegaButton);
            toolboxPanel.Controls.Add(alphaButton);
            toolboxPanel.Controls.Add(tauButton);
            toolboxPanel.Controls.Add(greekButton);
            // Dalsze ustawienia toolboxPanel: położenie, rozmiar, napisy.
            toolboxPanel.Dock = System.Windows.Forms.DockStyle.Top;
            toolboxPanel.Name = "toolboxPanel";
            toolboxPanel.Padding = new System.Windows.Forms.Padding(0, 2, 0, 4);
            toolboxPanel.Size = new System.Drawing.Size(400, 40);
            toolboxPanel.TabIndex = 1;
            //
            // fractionButton: przycisk „a/b”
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
            // powerButton: przycisk „xⁿ”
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
            // expButton: przycisk „eˣ”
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
            // sinButton: przycisk „sin”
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
            // cosButton: przycisk „cos”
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
            // sinhButton: przycisk „sinh”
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
            // coshButton: przycisk „cosh”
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
            // parenthesesButton: przycisk „( )”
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
            // derivativeButton: przycisk „d/dt”
            //
            derivativeButton.AccessibleDescription = Ui.LaplaceToolDerivativeHint;
            derivativeButton.AccessibleName = Ui.LaplaceToolDerivative;
            derivativeButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            derivativeButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            derivativeButton.Name = "derivativeButton";
            derivativeButton.Size = new System.Drawing.Size(50, 34);
            derivativeButton.TabIndex = 20;
            derivativeButton.Text = Ui.LaplaceToolDerivative;
            toolTip.SetToolTip(derivativeButton, Ui.LaplaceToolDerivativeHint);
            derivativeButton.UseVisualStyleBackColor = true;
            derivativeButton.Click += toolButton_Click;
            //
            // deltaButton: przycisk „δ(t)”
            //
            deltaButton.AccessibleDescription = Ui.LaplaceToolDeltaHint;
            deltaButton.AccessibleName = Ui.LaplaceToolDelta;
            deltaButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            deltaButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            deltaButton.Name = "deltaButton";
            deltaButton.Size = new System.Drawing.Size(50, 34);
            deltaButton.TabIndex = 21;
            deltaButton.Text = Ui.LaplaceToolDelta;
            toolTip.SetToolTip(deltaButton, Ui.LaplaceToolDeltaHint);
            deltaButton.UseVisualStyleBackColor = true;
            deltaButton.Click += toolButton_Click;
            //
            // timeButton: przycisk „t”
            //
            timeButton.AccessibleDescription = Ui.LaplaceToolTimeHint;
            timeButton.AccessibleName = Ui.LaplaceToolTime;
            timeButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            timeButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            timeButton.Name = "timeButton";
            timeButton.Size = new System.Drawing.Size(50, 34);
            timeButton.TabIndex = 22;
            timeButton.Text = Ui.LaplaceToolTime;
            toolTip.SetToolTip(timeButton, Ui.LaplaceToolTimeHint);
            timeButton.UseVisualStyleBackColor = true;
            timeButton.Click += toolButton_Click;
            //
            // sButton: przycisk „s”
            //
            sButton.AccessibleDescription = Ui.LaplaceToolSHint;
            sButton.AccessibleName = Ui.LaplaceToolS;
            sButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            sButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            sButton.Name = "sButton";
            sButton.Size = new System.Drawing.Size(50, 34);
            sButton.TabIndex = 23;
            sButton.Text = Ui.LaplaceToolS;
            toolTip.SetToolTip(sButton, Ui.LaplaceToolSHint);
            sButton.UseVisualStyleBackColor = true;
            sButton.Click += toolButton_Click;
            //
            // zeroPlusButton: przycisk „0⁺”
            //
            zeroPlusButton.AccessibleDescription = Ui.LaplaceToolZeroPlusHint;
            zeroPlusButton.AccessibleName = Ui.LaplaceToolZeroPlus;
            zeroPlusButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            zeroPlusButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            zeroPlusButton.Name = "zeroPlusButton";
            zeroPlusButton.Size = new System.Drawing.Size(50, 34);
            zeroPlusButton.TabIndex = 24;
            zeroPlusButton.Text = Ui.LaplaceToolZeroPlus;
            toolTip.SetToolTip(zeroPlusButton, Ui.LaplaceToolZeroPlusHint);
            zeroPlusButton.UseVisualStyleBackColor = true;
            zeroPlusButton.Click += toolButton_Click;
            //
            // sqrtButton: przycisk „√”
            //
            sqrtButton.AccessibleDescription = Ui.LaplaceToolSqrtHint;
            sqrtButton.AccessibleName = Ui.LaplaceToolSqrt;
            sqrtButton.Font = new System.Drawing.Font("Segoe UI", 11F);
            sqrtButton.Margin = new System.Windows.Forms.Padding(0, 0, 4, 4);
            sqrtButton.Name = "sqrtButton";
            sqrtButton.Size = new System.Drawing.Size(50, 34);
            sqrtButton.TabIndex = 25;
            sqrtButton.Text = Ui.LaplaceToolSqrt;
            toolTip.SetToolTip(sqrtButton, Ui.LaplaceToolSqrtHint);
            sqrtButton.UseVisualStyleBackColor = true;
            sqrtButton.Click += toolButton_Click;
            //
            // stepButton: przycisk „1(t)”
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
            // firstButton: przycisk „x′”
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
            // secondButton: przycisk „x″”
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
            // thirdButton: przycisk „x‴”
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
            // functionButton: przycisk „x(t)”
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
            // omegaButton: przycisk „ω”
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
            // alphaButton: przycisk „α”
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
            // tauButton: przycisk „τ”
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
            // greekButton: przycisk „α β …”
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
            // equationEditor: edytor równania „Równanie różniczkowe”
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
            // syntaxLabel: etykieta „/ robi ułamek z kreską, ^ wykładnik; +, −, =, przecinek i spacja na…”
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
            // previewLabel: etykieta „Podgląd (tak program rozumie równanie)”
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
            // previewView: wzór „Podgląd (tak program rozumie równanie)”
            //
            previewView.AccessibleName = Ui.LaplacePreviewLabel;
            previewView.AccessibleRole = System.Windows.Forms.AccessibleRole.Graphic;
            previewView.Block = true;
            previewView.Dock = System.Windows.Forms.DockStyle.Top;
            previewView.Name = "previewView";
            previewView.Size = new System.Drawing.Size(400, 56);
            previewView.TabIndex = 4;
            //
            // systemPreviewPanel: podgląd układu równań, każde równanie w osobnej linii (LDZ-036)
            //
            systemPreviewPanel.AccessibleName = Ui.LaplacePreviewLabel;
            systemPreviewPanel.Dock = System.Windows.Forms.DockStyle.Top;
            systemPreviewPanel.Name = "systemPreviewPanel";
            systemPreviewPanel.Size = new System.Drawing.Size(400, 56);
            systemPreviewPanel.TabIndex = 4;
            systemPreviewPanel.Visible = false;
            //
            // variablesLabel: etykieta z niewiadomą i parametrami równania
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
            // problemLabel: etykieta „Nie da się rozwiązać”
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
            // conditionsLabel: etykieta „Warunki początkowe”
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
            // conditionsPanel: panel układający kontrolki w rzędzie „Warunki początkowe”
            //
            conditionsPanel.AccessibleName = Ui.LaplaceConditionsLabel;
            conditionsPanel.AutoSize = true;
            // Kontrolki umieszczone w conditionsPanel.
            conditionsPanel.Controls.Add(conditionsEmptyLabel);
            // Dalsze ustawienia conditionsPanel: położenie, rozmiar, napisy.
            conditionsPanel.Dock = System.Windows.Forms.DockStyle.Top;
            conditionsPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            conditionsPanel.Name = "conditionsPanel";
            conditionsPanel.Size = new System.Drawing.Size(400, 40);
            conditionsPanel.TabIndex = 7;
            conditionsPanel.WrapContents = false;
            //
            // conditionsEmptyLabel: etykieta „Pola warunków pojawią się po wpisaniu równania (tyle, ile wynosi jego…”
            //
            conditionsEmptyLabel.AccessibleName = Ui.LaplaceConditionsEmpty;
            conditionsEmptyLabel.Margin = new System.Windows.Forms.Padding(0);
            conditionsEmptyLabel.Name = "conditionsEmptyLabel";
            conditionsEmptyLabel.Size = new System.Drawing.Size(380, 40);
            conditionsEmptyLabel.TabIndex = 0;
            conditionsEmptyLabel.Tag = "muted";
            conditionsEmptyLabel.Text = Ui.LaplaceConditionsEmpty;
            //
            // solveActionButton: przycisk „Rozwiąż (Enter)”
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
            // solveBar: panel „Rozwiąż (Enter)”
            //
            solveBar.AccessibleName = Ui.LaplaceSolveButton;
            // Kontrolki umieszczone w solveBar.
            solveBar.Controls.Add(solveActionButton);
            // Dalsze ustawienia solveBar: położenie, rozmiar, napisy.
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
            // resultBar: panel „Wynik”
            //
            resultBar.AccessibleName = Ui.LaplaceResultBar;
            // Kontrolki umieszczone w resultBar.
            resultBar.Controls.Add(resultView);
            resultBar.Controls.Add(copyResultButton);
            resultBar.Controls.Add(verifiedBadge);
            // Dalsze ustawienia resultBar: położenie, rozmiar, napisy.
            resultBar.Dock = System.Windows.Forms.DockStyle.Top;
            resultBar.Name = "resultBar";
            resultBar.Padding = new System.Windows.Forms.Padding(12, 4, 12, 4);
            resultBar.Size = new System.Drawing.Size(300, 64);
            resultBar.TabIndex = 2;
            resultBar.Visible = false;
            //
            // resultView: wzór „Wynik”
            //
            resultView.AccessibleName = Ui.LaplaceResultBar;
            resultView.AccessibleRole = System.Windows.Forms.AccessibleRole.Graphic;
            resultView.Block = true;
            resultView.Dock = System.Windows.Forms.DockStyle.Fill;
            resultView.Name = "resultView";
            resultView.TabIndex = 0;
            //
            // copyResultButton: przycisk „Kopiuj”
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
            // verifiedBadge: odznaka „Sprawdzone N metodami”
            //
            verifiedBadge.AccessibleName = Ui.SolutionVerifiedByTitle;
            verifiedBadge.AutoSize = true;
            verifiedBadge.Dock = System.Windows.Forms.DockStyle.Bottom;
            verifiedBadge.Name = "verifiedBadge";
            verifiedBadge.Padding = new System.Windows.Forms.Padding(0, 2, 0, 2);
            verifiedBadge.TabIndex = 2;
            verifiedBadge.Visible = false;
            //
            // solutionLabel: etykieta „Rozwiązanie”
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
            // resultsPanel: panel „Rozwiązanie”
            //
            resultsPanel.AccessibleName = Ui.LaplaceSolutionLabel;
            resultsPanel.AutoScroll = true;
            // Kontrolki umieszczone w resultsPanel.
            resultsPanel.Controls.Add(solutionEmptyLabel);
            resultsPanel.Controls.Add(solutionExampleLink);
            // Dalsze ustawienia resultsPanel: położenie, rozmiar, napisy.
            resultsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            resultsPanel.Name = "resultsPanel";
            resultsPanel.TabIndex = 1;
            resultsPanel.Resize += resultsPanel_Resize;
            //
            // solutionEmptyLabel: etykieta „Tu pojawi się rozwiązanie krok po kroku. Wpisz równanie i naciśnij…”
            //
            solutionEmptyLabel.AccessibleName = Ui.LaplaceSolutionEmpty;
            solutionEmptyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            solutionEmptyLabel.Name = "solutionEmptyLabel";
            solutionEmptyLabel.Padding = new System.Windows.Forms.Padding(12);
            solutionEmptyLabel.TabIndex = 0;
            solutionEmptyLabel.Tag = "muted";
            solutionEmptyLabel.Text = Ui.LaplaceSolutionEmpty;
            //
            // solutionExampleLink: odnośnik „Wczytaj przykład: Zestaw 1 (z zajęć)” nad podpowiedzią
            //
            solutionExampleLink.AccessibleName = Ui.LaplaceExampleSetLink;
            solutionExampleLink.AutoSize = true;
            solutionExampleLink.Dock = System.Windows.Forms.DockStyle.Top;
            solutionExampleLink.Name = "solutionExampleLink";
            solutionExampleLink.Padding = new System.Windows.Forms.Padding(12, 12, 12, 0);
            solutionExampleLink.TabIndex = 1;
            solutionExampleLink.TabStop = true;
            solutionExampleLink.Text = Ui.LaplaceExampleSetLink;
            solutionExampleLink.LinkClicked += solutionExampleLink_LinkClicked;
            //
            // LaplaceForm: całe okno, tytuł „Transformata Laplace’a · BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(1280, 800);
            MinimumSize = new System.Drawing.Size(900, 560);
            Name = "LaplaceForm";
            Text = Ui.LaplaceWindowTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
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
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        private System.Windows.Forms.ToolStripMenuItem changeSectionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem settingsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editMenu;
        private System.Windows.Forms.ToolStripMenuItem undoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem redoMenuItem;
        private System.Windows.Forms.ToolStripSeparator editSeparator;
        private System.Windows.Forms.ToolStripMenuItem clearMenuItem;
        // Kreska i pozycja „Ćwiczenia…”.
        private System.Windows.Forms.ToolStripSeparator practiceSeparator;
        private System.Windows.Forms.ToolStripMenuItem practiceMenuItem;
        // Pole pozycji „Wykres rozwiązania”.
        private System.Windows.Forms.ToolStripMenuItem plotMenuItem;
        // Pole pozycji „Rozwiąż metodą klasyczną”.
        private System.Windows.Forms.ToolStripMenuItem classicalMenuItem;
        // Pole pozycji „Wklej zestaw zadań”.
        private System.Windows.Forms.ToolStripMenuItem pasteSetMenuItem;
        // Pole pozycji „Zadania z obrazu…”.
        private System.Windows.Forms.ToolStripMenuItem photoMenuItem;
        // Pola pozycji plików zadań: nowe, otwórz.
        private System.Windows.Forms.ToolStripMenuItem newTaskMenuItem;
        private System.Windows.Forms.ToolStripMenuItem openTaskMenuItem;
        // Zapisz, zapisz jako.
        private System.Windows.Forms.ToolStripMenuItem saveTaskMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveTaskAsMenuItem;
        // Ostatnio otwierane i kreska.
        private System.Windows.Forms.ToolStripMenuItem recentTaskMenuItem;
        private System.Windows.Forms.ToolStripSeparator taskFileSeparator;
        // Pole nagłówka listy zestawu.
        private System.Windows.Forms.Label setLabel;
        // Pole listy zestawu.
        private System.Windows.Forms.ListBox setList;
        // Pole przycisku „Rozwiąż wszystkie”.
        private System.Windows.Forms.Button solveAllButton;
        private System.Windows.Forms.ToolStripMenuItem taskMenu;
        private System.Windows.Forms.ToolStripMenuItem solveMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpMenu;
        private System.Windows.Forms.ToolStripMenuItem aboutMenuItem;
        private System.Windows.Forms.ToolStripMenuItem projectMenuItem;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.ToolStripMenuItem savePdfMenuItem;
        // Pole pozycji „Zapisz PDF: tylko wyniki…”.
        private System.Windows.Forms.ToolStripMenuItem savePdfResultsMenuItem;
        // Pola przełącznika szczegółowości i jego poziomów.
        private System.Windows.Forms.ToolStripDropDownButton detailDropDown;
        private System.Windows.Forms.ToolStripMenuItem detailBriefMenuItem;
        private System.Windows.Forms.ToolStripMenuItem detailNormalMenuItem;
        private System.Windows.Forms.ToolStripMenuItem detailDetailedMenuItem;
        private System.Windows.Forms.ToolStripDropDownButton theoryDropDown;
        private System.Windows.Forms.ToolStripMenuItem theoryIntroMenuItem;
        private System.Windows.Forms.ToolStripSeparator theorySeparator;
        private System.Windows.Forms.ToolStripMenuItem theoryFormulasMenuItem;
        private System.Windows.Forms.ToolStripMenuItem theoryExplainedMenuItem;
        private System.Windows.Forms.ToolStripMenuItem theoryDerivationsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem theoryFullMenuItem;
        // Pole pozycji „Podgląd wydruku…”.
        private System.Windows.Forms.ToolStripMenuItem printPreviewMenuItem;
        // Pola kopiowania rozwiązania: kreska i trzy pozycje.
        private System.Windows.Forms.ToolStripSeparator copySeparator;
        private System.Windows.Forms.ToolStripMenuItem copySolutionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyLatexMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyPlotMenuItem;
        private System.Windows.Forms.ToolStripMenuItem printMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyResultMenuItem;
        private System.Windows.Forms.ToolStripSeparator fileSeparator;
        private System.Windows.Forms.ToolStripMenuItem cutMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyMenuItem;
        private System.Windows.Forms.ToolStripMenuItem pasteMenuItem;
        private System.Windows.Forms.ToolStripMenuItem selectAllMenuItem;
        private System.Windows.Forms.ToolStripMenuItem shortcutsMenuItem;
        // Pole pozycji „Jak zapisywać zadania”.
        private System.Windows.Forms.ToolStripMenuItem notationMenuItem;
        private System.Windows.Forms.ToolStripMenuItem tableMenuItem;
        // Pole pozycji „Teoria” i dalsze pola menu.
        private System.Windows.Forms.ToolStripMenuItem theoryMenuItem;
        private System.Windows.Forms.ToolStripMenuItem reportProblemMenuItem;
        private System.Windows.Forms.ToolStripSeparator helpSeparator;
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        private System.Windows.Forms.ToolStripMenuItem example3MenuItem;
        private System.Windows.Forms.ToolStripMenuItem example4MenuItem;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.ToolStripMenuItem example5MenuItem;
        private System.Windows.Forms.ToolStripMenuItem example6MenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleForcedMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleThirdMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleRlMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleOscillatorMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleInertiaMenuItem;
        private System.Windows.Forms.ToolStripSeparator examplesSeparator;
        private System.Windows.Forms.ToolStripMenuItem examplesMenu;
        // Pola menu „Widok” i podmenu „Postać wyniku”.
        private System.Windows.Forms.ToolStripMenuItem viewMenu;
        private System.Windows.Forms.ToolStripMenuItem resultFormMenuItem;
        // Widok rozwiązania: kreska, zeszyt, karty.
        private System.Windows.Forms.ToolStripSeparator notebookSeparator;
        private System.Windows.Forms.ToolStripMenuItem notebookMenuItem;
        private System.Windows.Forms.ToolStripMenuItem cardsMenuItem;
        // Postać dla biegunów zespolonych i kreska.
        private System.Windows.Forms.ToolStripMenuItem complexFormMenuItem;
        private System.Windows.Forms.ToolStripSeparator resultFormSeparator;
        // Ułamki i kreska.
        private System.Windows.Forms.ToolStripMenuItem fractionsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem decimalsMenuItem;
        private System.Windows.Forms.ToolStripSeparator resultDomainSeparator;
        // Dopiski.
        private System.Windows.Forms.ToolStripMenuItem plainResultMenuItem;
        private System.Windows.Forms.ToolStripMenuItem stepResultMenuItem;
        private System.Windows.Forms.ToolStripMenuItem positiveTimeMenuItem;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.FlowLayoutPanel toolboxPanel;
        private System.Windows.Forms.Button fractionButton;
        private System.Windows.Forms.Button powerButton;
        private System.Windows.Forms.Button expButton;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Button sinButton;
        private System.Windows.Forms.Button cosButton;
        private System.Windows.Forms.Button sinhButton;
        private System.Windows.Forms.Button coshButton;
        private System.Windows.Forms.Button parenthesesButton;
        private System.Windows.Forms.Button stepButton;
        // Przycisk „d/dt”.
        private System.Windows.Forms.Button derivativeButton;
        // Przycisk „δ(t)”.
        private System.Windows.Forms.Button deltaButton;
        // Przycisk „t”.
        private System.Windows.Forms.Button timeButton;
        // Przycisk „s”.
        private System.Windows.Forms.Button sButton;
        // Przycisk „0⁺”.
        private System.Windows.Forms.Button zeroPlusButton;
        // Przycisk „√”.
        private System.Windows.Forms.Button sqrtButton;
        private System.Windows.Forms.Button firstButton;
        private System.Windows.Forms.Button secondButton;
        private System.Windows.Forms.Button thirdButton;
        private System.Windows.Forms.Button functionButton;
        private System.Windows.Forms.Button omegaButton;
        private System.Windows.Forms.Button alphaButton;
        private System.Windows.Forms.Button tauButton;
        private System.Windows.Forms.Button greekButton;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Label variablesLabel;
        private System.Windows.Forms.Label equationLabel;
        private BlokLab.WinForms.Formulas.EquationEditor equationEditor;
        private System.Windows.Forms.Label syntaxLabel;
        private System.Windows.Forms.Label previewLabel;
        private BlokLab.WinForms.Formulas.MathView previewView;
        // Podgląd układu równań: wzory jeden pod drugim.
        private BlokLab.WinForms.Controls.StackPanel systemPreviewPanel;
        private System.Windows.Forms.Label problemLabel;
        private System.Windows.Forms.Label conditionsLabel;
        private System.Windows.Forms.FlowLayoutPanel conditionsPanel;
        private System.Windows.Forms.Label conditionsEmptyLabel;
        private System.Windows.Forms.Button solveActionButton;
        private System.Windows.Forms.Panel solveBar;
        private System.Windows.Forms.Panel resultBar;
        private BlokLab.WinForms.Formulas.MathView resultView;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Button copyResultButton;
        private System.Windows.Forms.Label verifiedBadge;
        private System.Windows.Forms.Label solutionLabel;
        private System.Windows.Forms.Panel resultsPanel;
        private System.Windows.Forms.Label solutionEmptyLabel;
        private System.Windows.Forms.LinkLabel solutionExampleLink;
        private System.Windows.Forms.ToolStripMenuItem exampleSetMenuItem;
        private System.Windows.Forms.ToolStripSeparator exampleSetSeparator;
        private System.Windows.Forms.ToolStripMenuItem exampleOriginalsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleFirstOrderMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleSecondOrderMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleSystemsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exampleDelaysMenuItem;
        private System.Windows.Forms.ToolStripSeparator exampleGroupsSeparator;
    }
}
