// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Część okna ćwiczeń działu Laplace’a tworzona przez projektanta.
partial class LaplacePracticeForm
{
    // Kontener komponentów.
    private System.ComponentModel.IContainer components = null;

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne i są komponenty…
        if (disposing && (components != null))
        {
            // …zwalniamy je.
            components.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // Kontrolki okna (kod projektanta).
    private void InitializeComponent()
    {
        // Układ: tabela wierszy.
        layoutPanel = new System.Windows.Forms.TableLayoutPanel();
        // Nagłówek.
        headingLabel = new System.Windows.Forms.Label();
        // Pasek poziomu.
        levelPanel = new System.Windows.Forms.FlowLayoutPanel();
        levelLabel = new System.Windows.Forms.Label();
        levelComboBox = new System.Windows.Forms.ComboBox();
        newButton = new System.Windows.Forms.Button();
        // Treść zadania.
        taskLabel = new System.Windows.Forms.Label();
        // Pasek odpowiedzi.
        answerPanel = new System.Windows.Forms.TableLayoutPanel();
        answerLabel = new System.Windows.Forms.Label();
        answerTextBox = new System.Windows.Forms.TextBox();
        // Przyciski.
        buttonsPanel = new System.Windows.Forms.FlowLayoutPanel();
        checkButton = new System.Windows.Forms.Button();
        solutionButton = new System.Windows.Forms.Button();
        // Podpowiedź (LDZ-024).
        hintButton = new System.Windows.Forms.Button();
        hintLabel = new System.Windows.Forms.Label();
        // Pasek kroku: rodzaj, pole, przycisk i werdykt (LDZ-023).
        stepPanel = new System.Windows.Forms.TableLayoutPanel();
        stepKindComboBox = new System.Windows.Forms.ComboBox();
        stepTextBox = new System.Windows.Forms.TextBox();
        checkStepButton = new System.Windows.Forms.Button();
        stepVerdictLabel = new System.Windows.Forms.Label();
        // Werdykt i licznik.
        verdictLabel = new System.Windows.Forms.Label();
        scoreLabel = new System.Windows.Forms.Label();
        // Wstrzymujemy układ.
        layoutPanel.SuspendLayout();
        levelPanel.SuspendLayout();
        answerPanel.SuspendLayout();
        buttonsPanel.SuspendLayout();
        stepPanel.SuspendLayout();
        SuspendLayout();
        //
        // layoutPanel: wiersze okna od góry
        //
        layoutPanel.ColumnCount = 1;
        layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        // Kontrolki w kolejnych wierszach.
        layoutPanel.Controls.Add(headingLabel, 0, 0);
        layoutPanel.Controls.Add(levelPanel, 0, 1);
        layoutPanel.Controls.Add(taskLabel, 0, 2);
        layoutPanel.Controls.Add(answerPanel, 0, 3);
        layoutPanel.Controls.Add(buttonsPanel, 0, 4);
        layoutPanel.Controls.Add(verdictLabel, 0, 5);
        layoutPanel.Controls.Add(hintLabel, 0, 6);
        layoutPanel.Controls.Add(stepPanel, 0, 7);
        layoutPanel.Controls.Add(stepVerdictLabel, 0, 8);
        layoutPanel.Controls.Add(scoreLabel, 0, 9);
        // Wypełnia okno, z marginesem.
        layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        layoutPanel.Padding = new System.Windows.Forms.Padding(16);
        layoutPanel.Name = "layoutPanel";
        // Dziesięć wierszy: werdykt kroku rośnie, reszta na zawartość.
        layoutPanel.RowCount = 10;
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        layoutPanel.TabIndex = 0;
        //
        // headingLabel: nagłówek „Ćwiczenia: sprawdź mój wynik”
        //
        headingLabel.AutoSize = true;
        headingLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
        headingLabel.Name = "headingLabel";
        headingLabel.Text = Ui.LaplacePracticeHeading;
        //
        // levelPanel: poziom i „Nowe zadanie”
        //
        levelPanel.AutoSize = true;
        levelPanel.Controls.Add(levelLabel);
        levelPanel.Controls.Add(levelComboBox);
        levelPanel.Controls.Add(newButton);
        // Szerokość okna.
        levelPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        levelPanel.Name = "levelPanel";
        levelPanel.TabIndex = 0;
        //
        // levelLabel: „Poziom:”
        //
        levelLabel.AutoSize = true;
        levelLabel.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
        levelLabel.Name = "levelLabel";
        levelLabel.Text = Ui.LaplacePracticeLevel;
        //
        // levelComboBox: łatwy, średni, trudny
        //
        levelComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        levelComboBox.Items.AddRange(new object[] { Ui.LaplacePracticeEasy, Ui.LaplacePracticeMedium, Ui.LaplacePracticeHard });
        levelComboBox.Name = "levelComboBox";
        levelComboBox.Size = new System.Drawing.Size(320, 28);
        levelComboBox.AccessibleName = Ui.LaplacePracticeLevel;
        levelComboBox.TabIndex = 0;
        //
        // newButton: „Nowe zadanie” (Ctrl+N)
        //
        newButton.AutoSize = true;
        newButton.Margin = new System.Windows.Forms.Padding(12, 3, 3, 3);
        newButton.Name = "newButton";
        newButton.Text = Ui.LaplacePracticeNew;
        newButton.TabIndex = 1;
        newButton.Click += newButton_Click;
        //
        // taskLabel: treść zadania
        //
        taskLabel.AutoSize = true;
        taskLabel.Margin = new System.Windows.Forms.Padding(0, 16, 0, 16);
        taskLabel.MaximumSize = new System.Drawing.Size(840, 0);
        taskLabel.Name = "taskLabel";
        taskLabel.Text = Ui.LaplacePracticeEmpty;
        //
        // answerPanel: „Twój wynik f(t) =” i pole
        //
        answerPanel.AutoSize = true;
        answerPanel.ColumnCount = 2;
        answerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        answerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        answerPanel.Controls.Add(answerLabel, 0, 0);
        answerPanel.Controls.Add(answerTextBox, 1, 0);
        // Szerokość okna.
        answerPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        answerPanel.Name = "answerPanel";
        answerPanel.RowCount = 1;
        answerPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        answerPanel.TabIndex = 1;
        //
        // answerLabel: „Twój wynik f(t) =”
        //
        answerLabel.AutoSize = true;
        answerLabel.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
        answerLabel.Name = "answerLabel";
        answerLabel.Text = Ui.LaplacePracticeAnswerOriginal;
        //
        // answerTextBox: wynik studenta (Enter sprawdza)
        //
        answerTextBox.AccessibleName = Ui.LaplacePracticeAnswerOriginal;
        answerTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
        answerTextBox.Name = "answerTextBox";
        answerTextBox.TabIndex = 0;
        //
        // buttonsPanel: „Sprawdź” i „Pokaż rozwiązanie”
        //
        buttonsPanel.AutoSize = true;
        buttonsPanel.Controls.Add(checkButton);
        buttonsPanel.Controls.Add(hintButton);
        buttonsPanel.Controls.Add(solutionButton);
        // Szerokość okna.
        buttonsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        buttonsPanel.Margin = new System.Windows.Forms.Padding(0, 8, 0, 8);
        buttonsPanel.Name = "buttonsPanel";
        buttonsPanel.TabIndex = 2;
        //
        // checkButton: „Sprawdź” (Enter)
        //
        checkButton.AutoSize = true;
        checkButton.Name = "checkButton";
        checkButton.Text = Ui.LaplacePracticeCheck;
        checkButton.TabIndex = 0;
        checkButton.Click += checkButton_Click;
        //
        // solutionButton: „Pokaż rozwiązanie” w oknie działu
        //
        solutionButton.AutoSize = true;
        solutionButton.Name = "solutionButton";
        solutionButton.Text = Ui.LaplacePracticeSolution;
        solutionButton.TabIndex = 2;
        solutionButton.Click += solutionButton_Click;
        //
        // stepPanel: „Sprawdź mój krok”: rodzaj kroku, pole i przycisk
        //
        stepPanel.AutoSize = true;
        stepPanel.ColumnCount = 3;
        stepPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        stepPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        stepPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        stepPanel.Controls.Add(stepKindComboBox, 0, 0);
        stepPanel.Controls.Add(stepTextBox, 1, 0);
        stepPanel.Controls.Add(checkStepButton, 2, 0);
        // Szerokość okna.
        stepPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        stepPanel.Margin = new System.Windows.Forms.Padding(0, 16, 0, 4);
        stepPanel.Name = "stepPanel";
        stepPanel.RowCount = 1;
        stepPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        stepPanel.TabIndex = 3;
        //
        // stepKindComboBox: X(s), rozkład na ułamki proste, dopełnienie do kwadratu
        //
        stepKindComboBox.AccessibleName = Ui.LaplacePracticeStepKind;
        stepKindComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        stepKindComboBox.Items.AddRange(new object[] { Ui.LaplacePracticeStepTransform, Ui.LaplacePracticeStepDecomposition, Ui.LaplacePracticeStepSquare });
        stepKindComboBox.Name = "stepKindComboBox";
        stepKindComboBox.Size = new System.Drawing.Size(300, 28);
        stepKindComboBox.TabIndex = 0;
        //
        // stepTextBox: wynik pośredni studenta
        //
        stepTextBox.AccessibleName = Ui.LaplacePracticeStepBox;
        stepTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
        stepTextBox.Name = "stepTextBox";
        stepTextBox.PlaceholderText = Ui.LaplacePracticeStepPlaceholder;
        stepTextBox.TabIndex = 1;
        //
        // checkStepButton: „Sprawdź krok”
        //
        checkStepButton.AutoSize = true;
        checkStepButton.Name = "checkStepButton";
        checkStepButton.Text = Ui.LaplacePracticeCheckStep;
        checkStepButton.TabIndex = 2;
        checkStepButton.Click += checkStepButton_Click;
        //
        // stepVerdictLabel: „dobrze” albo różnica
        //
        stepVerdictLabel.AutoSize = true;
        stepVerdictLabel.MaximumSize = new System.Drawing.Size(840, 0);
        stepVerdictLabel.Name = "stepVerdictLabel";
        stepVerdictLabel.Text = "";
        //
        // hintButton: „Podpowiedź” (kolejne kliknięcia: poziom 1, 2, 3)
        //
        hintButton.AutoSize = true;
        hintButton.Name = "hintButton";
        hintButton.Text = Ui.LaplacePracticeHint;
        hintButton.TabIndex = 1;
        hintButton.Click += hintButton_Click;
        //
        // hintLabel: treść podpowiedzi
        //
        hintLabel.AutoSize = true;
        hintLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
        hintLabel.MaximumSize = new System.Drawing.Size(840, 0);
        hintLabel.Name = "hintLabel";
        hintLabel.Text = "";
        //
        // verdictLabel: werdykt i diagnoza
        //
        verdictLabel.AutoSize = true;
        verdictLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
        verdictLabel.MaximumSize = new System.Drawing.Size(840, 0);
        verdictLabel.Name = "verdictLabel";
        verdictLabel.Text = "";
        //
        // scoreLabel: „Poprawne: 1 z 3”
        //
        scoreLabel.AutoSize = true;
        scoreLabel.Name = "scoreLabel";
        scoreLabel.Text = "";
        //
        // LaplacePracticeForm: okno ćwiczeń
        //
        AcceptButton = checkButton;
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(900, 520);
        Controls.Add(layoutPanel);
        MinimumSize = new System.Drawing.Size(640, 400);
        // Nazwa, położenie i tytuł.
        Name = "LaplacePracticeForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = Ui.LaplacePracticeTitle;
        // Wznawiamy układ.
        stepPanel.ResumeLayout(false);
        stepPanel.PerformLayout();
        buttonsPanel.ResumeLayout(false);
        buttonsPanel.PerformLayout();
        answerPanel.ResumeLayout(false);
        answerPanel.PerformLayout();
        levelPanel.ResumeLayout(false);
        levelPanel.PerformLayout();
        layoutPanel.ResumeLayout(false);
        layoutPanel.PerformLayout();
        ResumeLayout(false);
    }

    // Pola kontrolek: układ i nagłówek.
    private System.Windows.Forms.TableLayoutPanel layoutPanel;
    private System.Windows.Forms.Label headingLabel;
    // Poziom i nowe zadanie.
    private System.Windows.Forms.FlowLayoutPanel levelPanel;
    private System.Windows.Forms.Label levelLabel;
    private System.Windows.Forms.ComboBox levelComboBox;
    private System.Windows.Forms.Button newButton;
    // Zadanie.
    private System.Windows.Forms.Label taskLabel;
    // Odpowiedź.
    private System.Windows.Forms.TableLayoutPanel answerPanel;
    private System.Windows.Forms.Label answerLabel;
    private System.Windows.Forms.TextBox answerTextBox;
    // Przyciski.
    private System.Windows.Forms.FlowLayoutPanel buttonsPanel;
    private System.Windows.Forms.Button checkButton;
    private System.Windows.Forms.Button solutionButton;
    // Podpowiedź.
    private System.Windows.Forms.Button hintButton;
    private System.Windows.Forms.Label hintLabel;
    // Sprawdzanie kroku.
    private System.Windows.Forms.TableLayoutPanel stepPanel;
    private System.Windows.Forms.ComboBox stepKindComboBox;
    private System.Windows.Forms.TextBox stepTextBox;
    private System.Windows.Forms.Button checkStepButton;
    private System.Windows.Forms.Label stepVerdictLabel;
    // Werdykt i licznik.
    private System.Windows.Forms.Label verdictLabel;
    private System.Windows.Forms.Label scoreLabel;
}
