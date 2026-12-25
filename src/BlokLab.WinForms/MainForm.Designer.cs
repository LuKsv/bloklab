namespace BlokLab.WinForms
{
    partial class MainForm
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
            newMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            examplesMenu = new System.Windows.Forms.ToolStripMenuItem();
            openMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            recentMenu = new System.Windows.Forms.ToolStripMenuItem();
            saveMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            saveAsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exportMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copyPictureMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            copySolutionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            fileSeparator = new System.Windows.Forms.ToolStripSeparator();
            printPreviewMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            printMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            savePdfMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Dalsze kontrolki okna.
            settingsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            printSeparator = new System.Windows.Forms.ToolStripSeparator();
            changeSectionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editMenu = new System.Windows.Forms.ToolStripMenuItem();
            undoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            redoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            viewMenu = new System.Windows.Forms.ToolStripMenuItem();
            themeMenu = new System.Windows.Forms.ToolStripMenuItem();
            sumStyleMenu = new System.Windows.Forms.ToolStripMenuItem();
            solutionPanelMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            solutionFullScreenMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            viewSeparator = new System.Windows.Forms.ToolStripSeparator();
            expressionMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            // Dalsze kontrolki okna.
            scriptMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            photoCompareMenu = new System.Windows.Forms.ToolStripMenuItem();
            learningMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            textMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            tasksMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            practiceMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            circuitsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            photoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            helpMenu = new System.Windows.Forms.ToolStripMenuItem();
            welcomeMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            shortcutsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            reportProblemMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            aboutMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            newButton = new System.Windows.Forms.ToolStripButton();
            // Dalsze kontrolki okna.
            openButton = new System.Windows.Forms.ToolStripButton();
            saveButton = new System.Windows.Forms.ToolStripButton();
            toolFileSeparator = new System.Windows.Forms.ToolStripSeparator();
            undoButton = new System.Windows.Forms.ToolStripButton();
            redoButton = new System.Windows.Forms.ToolStripButton();
            toolSeparator = new System.Windows.Forms.ToolStripSeparator();
            solveSeparator = new System.Windows.Forms.ToolStripSeparator();
            photoButton = new System.Windows.Forms.ToolStripButton();
            solveButton = new System.Windows.Forms.ToolStripButton();
            propertiesStatus = new System.Windows.Forms.ToolStripStatusLabel();
            statusSeparator = new System.Windows.Forms.ToolStripSeparator();
            stateStatus = new System.Windows.Forms.ToolStripStatusLabel();
            userStatus = new System.Windows.Forms.ToolStripStatusLabel();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            menuStrip.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)body).BeginInit();
            body.Panel1.SuspendLayout();
            body.Panel2.SuspendLayout();
            body.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)workspace).BeginInit();
            workspace.Panel1.SuspendLayout();
            workspace.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip: menu okna (pole z okna bazowego SectionShell)
            //
            menuStrip.AccessibleName = Ui.MenuBarLabel;
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, viewMenu, helpMenu });
            menuStrip.Location = new System.Drawing.Point(0, 0);
            menuStrip.Name = "menuStrip";
            menuStrip.Size = new System.Drawing.Size(1024, 24);
            menuStrip.TabIndex = 0;
            //
            // fileMenu: pozycja menu „Plik”
            //
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { newMenuItem, openMenuItem, recentMenu, saveMenuItem, saveAsMenuItem, examplesMenu, photoMenuItem, fileSeparator, exportMenuItem, copyPictureMenuItem, copySolutionMenuItem, printPreviewMenuItem, printMenuItem, savePdfMenuItem, printSeparator, settingsMenuItem, changeSectionMenuItem, exitMenuItem });
            fileMenu.Name = "fileMenu";
            fileMenu.Text = Ui.MenuFile;
            //
            // newMenuItem: pozycja menu „Nowy schemat”
            //
            newMenuItem.Name = "newMenuItem";
            newMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N;
            newMenuItem.Text = Ui.MenuNew;
            newMenuItem.Click += newMenuItem_Click;
            //
            // openMenuItem: pozycja menu „Otwórz…”
            //
            openMenuItem.Name = "openMenuItem";
            openMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O;
            openMenuItem.Text = Ui.MenuOpen;
            openMenuItem.Click += openMenuItem_Click;
            //
            // recentMenu: pozycja menu „Ostatnio otwierane”
            //
            recentMenu.Name = "recentMenu";
            recentMenu.Text = Ui.MenuRecent;
            //
            // saveMenuItem: pozycja menu „Zapisz”
            //
            saveMenuItem.Name = "saveMenuItem";
            saveMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S;
            saveMenuItem.Text = Ui.MenuSave;
            saveMenuItem.Click += saveMenuItem_Click;
            //
            // saveAsMenuItem: pozycja menu „Zapisz jako…”
            //
            saveAsMenuItem.Name = "saveAsMenuItem";
            saveAsMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.S;
            saveAsMenuItem.Text = Ui.MenuSaveAs;
            saveAsMenuItem.Click += saveAsMenuItem_Click;
            //
            // exportMenuItem: pozycja menu „Eksportuj rysunek…”
            //
            exportMenuItem.Name = "exportMenuItem";
            exportMenuItem.Text = Ui.MenuExport;
            exportMenuItem.Click += exportMenuItem_Click;
            //
            // copyPictureMenuItem: pozycja menu „Kopiuj rysunek”
            //
            copyPictureMenuItem.Name = "copyPictureMenuItem";
            copyPictureMenuItem.Text = Ui.MenuCopyPicture;
            copyPictureMenuItem.Click += copyPictureMenuItem_Click;
            //
            // copySolutionMenuItem: pozycja menu „Kopiuj rozwiązanie”
            //
            copySolutionMenuItem.Name = "copySolutionMenuItem";
            copySolutionMenuItem.Text = Ui.MenuCopySolution;
            copySolutionMenuItem.Click += copySolutionMenuItem_Click;
            //
            // examplesMenu
            //            //            //
            examplesMenu.Name = "examplesMenu";
            examplesMenu.Text = Ui.MenuExamples;
            //
            // fileSeparator: kreska oddzielająca
            //
            fileSeparator.Name = "fileSeparator";
            //
            // printPreviewMenuItem: pozycja menu „Podgląd wydruku…”
            //
            printPreviewMenuItem.Name = "printPreviewMenuItem";
            printPreviewMenuItem.Text = Ui.MenuPrintPreview;
            printPreviewMenuItem.Click += printPreviewMenuItem_Click;
            //
            // printMenuItem: pozycja menu „Drukuj…”
            //
            printMenuItem.Name = "printMenuItem";
            printMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.P;
            printMenuItem.Text = Ui.MenuPrint;
            printMenuItem.Click += printMenuItem_Click;
            //
            // savePdfMenuItem: pozycja menu „Zapisz rozwiązanie jako PDF…”
            //
            savePdfMenuItem.Name = "savePdfMenuItem";
            savePdfMenuItem.Text = Ui.MenuSavePdf;
            savePdfMenuItem.Click += savePdfMenuItem_Click;
            //
            // printSeparator: kreska oddzielająca
            //
            printSeparator.Name = "printSeparator";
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
            editMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { undoMenuItem, redoMenuItem });
            editMenu.Name = "editMenu";
            editMenu.Text = Ui.MenuEdit;
            //
            // undoMenuItem: pozycja menu „Cofnij”
            //
            undoMenuItem.Name = "undoMenuItem";
            undoMenuItem.ShortcutKeyDisplayString = Ui.EditorUndoShortcut;
            undoMenuItem.Text = Ui.ShortcutUndo;
            undoMenuItem.Click += undo_Click;
            //
            // redoMenuItem: pozycja menu „Ponów”
            //
            redoMenuItem.Name = "redoMenuItem";
            redoMenuItem.ShortcutKeyDisplayString = Ui.EditorRedoShortcut;
            redoMenuItem.Text = Ui.ShortcutRedo;
            redoMenuItem.Click += redo_Click;
            //
            // viewMenu: pozycja menu „Widok”
            //
            viewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { themeMenu, sumStyleMenu, solutionPanelMenuItem, solutionFullScreenMenuItem, scriptMenuItem, photoCompareMenu, learningMenuItem, viewSeparator, expressionMenuItem, textMenuItem, tasksMenuItem, practiceMenuItem, circuitsMenuItem });
            viewMenu.Name = "viewMenu";
            viewMenu.Text = Ui.MenuView;
            //
            // themeMenu: pozycja menu „Motyw”
            //
            themeMenu.Name = "themeMenu";
            themeMenu.Text = Ui.ThemeLabel;
            //
            // sumStyleMenu: pozycja menu „Styl sumatora”
            //
            sumStyleMenu.Name = "sumStyleMenu";
            sumStyleMenu.Text = Ui.SettingsSumStyle;
            //
            // solutionPanelMenuItem: pozycja menu „Panel rozwiązania”
            //
            solutionPanelMenuItem.Checked = true;
            solutionPanelMenuItem.CheckState = System.Windows.Forms.CheckState.Checked;
            solutionPanelMenuItem.Name = "solutionPanelMenuItem";
            solutionPanelMenuItem.Text = Ui.MenuSolutionPanel;
            solutionPanelMenuItem.Click += solutionPanelMenuItem_Click;
            //
            // solutionFullScreenMenuItem: pozycja menu „Rozwiązanie na pełnym ekranie”
            //
            solutionFullScreenMenuItem.Name = "solutionFullScreenMenuItem";
            solutionFullScreenMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F11;
            solutionFullScreenMenuItem.Text = Ui.MenuSolutionFullScreen;
            solutionFullScreenMenuItem.Click += solutionFullScreenMenuItem_Click;
            //
            // viewSeparator: kreska oddzielająca
            //
            viewSeparator.Name = "viewSeparator";
            //
            // photoCompareMenu: pozycja menu „Zdjęcie przy schemacie”
            //
            photoCompareMenu.Name = "photoCompareMenu";
            photoCompareMenu.Text = Ui.MenuPhotoCompare;
            //
            // scriptMenuItem: pozycja menu „Widok tekstowy (BlokScript)”
            //
            scriptMenuItem.CheckOnClick = false;
            scriptMenuItem.Name = "scriptMenuItem";
            scriptMenuItem.ShortcutKeyDisplayString = Ui.EditorScriptToggleShortcut;
            scriptMenuItem.Text = Ui.MenuScriptView;
            scriptMenuItem.Click += scriptMenuItem_Click;
            //
            // learningMenuItem: pozycja menu „Tryb nauki (odsłaniaj kroki po jednym)”
            //
            learningMenuItem.Name = "learningMenuItem";
            learningMenuItem.Text = Ui.SolutionLearningMode;
            learningMenuItem.Click += learningMenuItem_Click;
            //
            // textMenuItem: pozycja menu „Tekst”
            //
            textMenuItem.Name = "textMenuItem";
            textMenuItem.Text = Ui.MenuText;
            textMenuItem.Click += textMenuItem_Click;
            //
            // tasksMenuItem: pozycja menu „Zadania…”
            //
            tasksMenuItem.Name = "tasksMenuItem";
            tasksMenuItem.Text = Ui.MenuTasks;
            tasksMenuItem.Click += tasksMenuItem_Click;
            //
            // practiceMenuItem: pozycja menu „Ćwiczenia…”
            //
            practiceMenuItem.Name = "practiceMenuItem";
            practiceMenuItem.Text = Ui.MenuPractice;
            practiceMenuItem.Click += practiceMenuItem_Click;
            //
            // circuitsMenuItem: pozycja menu „Obwody…”
            //
            circuitsMenuItem.Name = "circuitsMenuItem";
            circuitsMenuItem.Text = Ui.MenuCircuits;
            circuitsMenuItem.Click += circuitsMenuItem_Click;
            //
            // photoMenuItem: pozycja menu „Wczytaj ze zdjęcia…”
            //
            photoMenuItem.Name = "photoMenuItem";
            photoMenuItem.Text = Ui.MenuPhoto;
            photoMenuItem.Click += photoMenuItem_Click;
            //
            // expressionMenuItem: pozycja menu „Wyrażenie”
            //
            expressionMenuItem.Name = "expressionMenuItem";
            expressionMenuItem.Text = Ui.MenuExpression;
            expressionMenuItem.Click += expressionMenuItem_Click;
            //
            // helpMenu: pozycja menu „Pomoc”
            //
            helpMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { welcomeMenuItem, shortcutsMenuItem, reportProblemMenuItem, aboutMenuItem });
            helpMenu.Name = "helpMenu";
            helpMenu.Text = Ui.MenuHelpWindows;
            //
            // welcomeMenuItem: pozycja menu „Powitanie”
            //
            welcomeMenuItem.Name = "welcomeMenuItem";
            welcomeMenuItem.Text = Ui.MenuWelcome;
            welcomeMenuItem.Click += welcomeMenuItem_Click;
            //
            // shortcutsMenuItem: pozycja menu „Skróty klawiszowe”
            //
            shortcutsMenuItem.Name = "shortcutsMenuItem";
            shortcutsMenuItem.ShortcutKeyDisplayString = Ui.ShortcutHelpKey;
            shortcutsMenuItem.Text = Ui.ShortcutHelpTitle;
            shortcutsMenuItem.Click += shortcutsMenuItem_Click;
            //
            // reportProblemMenuItem: pozycja menu „Zgłoś problem…”
            //
            reportProblemMenuItem.Name = "reportProblemMenuItem";
            reportProblemMenuItem.Text = Ui.MenuReportProblem;
            reportProblemMenuItem.Click += reportProblemMenuItem_Click;
            //
            // aboutMenuItem: pozycja menu „O projekcie”
            //
            aboutMenuItem.Name = "aboutMenuItem";
            aboutMenuItem.Text = Ui.MenuAbout;
            aboutMenuItem.Click += aboutMenuItem_Click;
            //
            // toolStrip: pasek narzędzi (pole z okna bazowego SectionShell)
            //
            toolStrip.AccessibleName = Ui.ToolbarLabel;
            toolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { newButton, openButton, saveButton, toolFileSeparator, undoButton, redoButton, toolSeparator, photoButton, solveSeparator, solveButton });
            toolStrip.Location = new System.Drawing.Point(0, 24);
            toolStrip.Name = "toolStrip";
            toolStrip.Size = new System.Drawing.Size(1024, 25);
            toolStrip.TabIndex = 1;
            //
            // newButton: przycisk paska narzędzi „Nowy”
            //
            newButton.AccessibleName = Ui.ToolNew;
            newButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            newButton.Name = "newButton";
            newButton.Text = Ui.ToolNew;
            newButton.ToolTipText = Ui.ToolNewTip;
            newButton.Click += newMenuItem_Click;
            //
            // openButton: przycisk paska narzędzi „Otwórz”
            //
            openButton.AccessibleName = Ui.ToolOpen;
            openButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            openButton.Name = "openButton";
            openButton.Text = Ui.ToolOpen;
            openButton.ToolTipText = Ui.ToolOpenTip;
            openButton.Click += openMenuItem_Click;
            //
            // saveButton: przycisk paska narzędzi „Zapisz”
            //
            saveButton.AccessibleName = Ui.ToolSave;
            saveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            saveButton.Name = "saveButton";
            saveButton.Text = Ui.ToolSave;
            saveButton.ToolTipText = Ui.ToolSaveTip;
            saveButton.Click += saveMenuItem_Click;
            //
            // toolFileSeparator: kreska oddzielająca
            //
            toolFileSeparator.Name = "toolFileSeparator";
            //
            // solveSeparator: kreska oddzielająca
            //
            solveSeparator.Name = "solveSeparator";
            //
            // undoButton: przycisk paska narzędzi „Cofnij”
            //
            undoButton.AccessibleName = Ui.ShortcutUndo;
            undoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            undoButton.Name = "undoButton";
            undoButton.Text = Ui.ShortcutUndo;
            undoButton.Click += undo_Click;
            //
            // redoButton: przycisk paska narzędzi „Ponów”
            //
            redoButton.AccessibleName = Ui.ShortcutRedo;
            redoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            redoButton.Name = "redoButton";
            redoButton.Text = Ui.ShortcutRedo;
            redoButton.Click += redo_Click;
            //
            // toolSeparator: kreska oddzielająca
            //
            toolSeparator.Name = "toolSeparator";
            //
            // photoButton: przycisk paska narzędzi „Ze zdjęcia”
            //
            photoButton.AccessibleName = Ui.PhotoButton;
            photoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            photoButton.Name = "photoButton";
            photoButton.Text = Ui.PhotoButton;
            photoButton.ToolTipText = Ui.PhotoButtonTip;
            photoButton.Click += photoMenuItem_Click;
            //
            // solveButton: przycisk paska narzędzi „Rozwiąż”
            //
            solveButton.AccessibleName = Ui.EditorSolve;
            solveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
            solveButton.Name = "solveButton";
            solveButton.Text = Ui.EditorSolve;
            solveButton.Click += solveButton_Click;
            //
            // statusStrip: pasek stanu (pole z okna bazowego SectionShell)
            //
            statusStrip.AccessibleName = Ui.StatusBarLabel;
            statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { propertiesStatus, statusSeparator, stateStatus, userStatus });
            statusStrip.Location = new System.Drawing.Point(0, 678);
            statusStrip.Name = "statusStrip";
            statusStrip.SizingGrip = false;
            statusStrip.Size = new System.Drawing.Size(1024, 22);
            statusStrip.TabIndex = 2;
            //
            // propertiesStatus: napis paska stanu o zaznaczonym elemencie
            //
            propertiesStatus.Name = "propertiesStatus";
            propertiesStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // statusSeparator: kreska oddzielająca
            //
            statusSeparator.Name = "statusSeparator";
            //
            // stateStatus: napis paska stanu o stanie schematu
            //
            stateStatus.Name = "stateStatus";
            stateStatus.Spring = true;
            stateStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // userStatus: napis paska stanu z zalogowanym użytkownikiem
            //
            userStatus.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            userStatus.Name = "userStatus";
            userStatus.Visible = false;
            //
            // body: podział okna na część lewą i prawą (pole z okna bazowego SectionShell)
            //
            body.AccessibleName = Ui.WindowLayoutLabel;
            body.Dock = System.Windows.Forms.DockStyle.Fill;
            body.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            body.Location = new System.Drawing.Point(0, 49);
            body.Name = "body";
            body.Panel1Shade = BlokLab.WinForms.Controls.PanelShade.Surface;
            body.Panel2Shade = BlokLab.WinForms.Controls.PanelShade.Bg;
            //
            // body.Panel1
            //
            body.Panel1.AccessibleName = Ui.EditorPaletteLabel;
            body.Panel1.Controls.Add(palettePanel);
            //
            // body.Panel2
            //
            body.Panel2.AccessibleName = Ui.WindowLayoutLabel;
            body.Panel2.Controls.Add(workspace);
            body.Size = new System.Drawing.Size(1024, 629);
            body.SplitterDistance = 104;
            body.TabIndex = 3;
            //
            // palettePanel: paleta elementów schematu (blok, sumator, wejście…)
            //
            palettePanel.AccessibleName = Ui.EditorPaletteLabel;
            palettePanel.AccessibleRole = System.Windows.Forms.AccessibleRole.ToolBar;
            palettePanel.AutoScroll = true;
            palettePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            palettePanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            palettePanel.Location = new System.Drawing.Point(0, 0);
            palettePanel.Name = "palettePanel";
            palettePanel.Size = new System.Drawing.Size(104, 629);
            palettePanel.TabIndex = 0;
            palettePanel.WrapContents = false;
            //
            // workspace: lewa część okna (pole z okna bazowego SectionShell)
            //
            workspace.AccessibleName = Ui.WindowLayoutLabel;
            workspace.Dock = System.Windows.Forms.DockStyle.Fill;
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            workspace.Location = new System.Drawing.Point(0, 0);
            workspace.Name = "workspace";
            workspace.Panel1Shade = BlokLab.WinForms.Controls.PanelShade.Surface;
            workspace.Panel2Shade = BlokLab.WinForms.Controls.PanelShade.Surface;
            //
            // workspace.Panel1
            //
            workspace.Panel1.AccessibleName = Ui.EditorCanvasLabel;
            workspace.Panel1.Controls.Add(canvasArea);
            //
            // workspace.Panel2
            //
            workspace.Panel2.AccessibleName = Ui.EditorSolutionLabel;
            workspace.Size = new System.Drawing.Size(916, 629);
            workspace.SplitterDistance = 552;
            workspace.TabIndex = 0;
            //
            // canvasArea: obszar zadania (pole z okna bazowego SectionShell)
            //
            canvasArea.AccessibleName = Ui.EditorCanvasLabel;
            canvasArea.AccessibleRole = System.Windows.Forms.AccessibleRole.Pane;
            canvasArea.Dock = System.Windows.Forms.DockStyle.Fill;
            canvasArea.Location = new System.Drawing.Point(0, 0);
            canvasArea.Name = "canvasArea";
            canvasArea.Size = new System.Drawing.Size(552, 629);
            canvasArea.TabIndex = 0;
            //
            // MainForm: całe okno, tytuł „BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(1024, 700);
            MinimumSize = new System.Drawing.Size(640, 480);
            Name = "MainForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AppName;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            menuStrip.ResumeLayout(false);
            menuStrip.PerformLayout();
            toolStrip.ResumeLayout(false);
            toolStrip.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            body.Panel1.ResumeLayout(false);
            body.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)body).EndInit();
            body.ResumeLayout(false);
            workspace.Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)workspace).EndInit();
            workspace.ResumeLayout(false);
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        private System.Windows.Forms.ToolStripMenuItem newMenuItem;
        private System.Windows.Forms.ToolStripMenuItem openMenuItem;
        private System.Windows.Forms.ToolStripMenuItem recentMenu;
        private System.Windows.Forms.ToolStripMenuItem saveMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveAsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exportMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copyPictureMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copySolutionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem examplesMenu;
        private System.Windows.Forms.ToolStripSeparator fileSeparator;
        private System.Windows.Forms.ToolStripMenuItem printPreviewMenuItem;
        private System.Windows.Forms.ToolStripMenuItem printMenuItem;
        private System.Windows.Forms.ToolStripMenuItem savePdfMenuItem;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.ToolStripSeparator printSeparator;
        private System.Windows.Forms.ToolStripMenuItem settingsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem changeSectionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editMenu;
        private System.Windows.Forms.ToolStripMenuItem undoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem redoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem viewMenu;
        private System.Windows.Forms.ToolStripMenuItem photoCompareMenu;
        private System.Windows.Forms.ToolStripMenuItem themeMenu;
        private System.Windows.Forms.ToolStripMenuItem sumStyleMenu;
        private System.Windows.Forms.ToolStripMenuItem solutionPanelMenuItem;
        private System.Windows.Forms.ToolStripMenuItem solutionFullScreenMenuItem;
        private System.Windows.Forms.ToolStripSeparator viewSeparator;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.ToolStripMenuItem expressionMenuItem;
        private System.Windows.Forms.ToolStripMenuItem scriptMenuItem;
        private System.Windows.Forms.ToolStripMenuItem learningMenuItem;
        private System.Windows.Forms.ToolStripMenuItem textMenuItem;
        private System.Windows.Forms.ToolStripMenuItem tasksMenuItem;
        private System.Windows.Forms.ToolStripMenuItem practiceMenuItem;
        private System.Windows.Forms.ToolStripMenuItem circuitsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem photoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpMenu;
        private System.Windows.Forms.ToolStripMenuItem welcomeMenuItem;
        private System.Windows.Forms.ToolStripMenuItem shortcutsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem reportProblemMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aboutMenuItem;
        private System.Windows.Forms.ToolStripButton newButton;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.ToolStripButton openButton;
        private System.Windows.Forms.ToolStripButton saveButton;
        private System.Windows.Forms.ToolStripSeparator toolFileSeparator;
        private System.Windows.Forms.ToolStripButton undoButton;
        private System.Windows.Forms.ToolStripButton redoButton;
        private System.Windows.Forms.ToolStripSeparator toolSeparator;
        private System.Windows.Forms.ToolStripSeparator solveSeparator;
        private System.Windows.Forms.ToolStripButton photoButton;
        private System.Windows.Forms.ToolStripButton solveButton;
        private System.Windows.Forms.ToolStripStatusLabel propertiesStatus;
        private System.Windows.Forms.ToolStripSeparator statusSeparator;
        private System.Windows.Forms.ToolStripStatusLabel stateStatus;
        private System.Windows.Forms.ToolStripStatusLabel userStatus;
    }
}
