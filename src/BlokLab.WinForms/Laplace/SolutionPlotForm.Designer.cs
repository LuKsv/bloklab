namespace BlokLab.WinForms.Laplace
{
    partial class SolutionPlotForm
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
            chart = new BlokLab.WinForms.Plots.LineChartView();
            readoutLabel = new System.Windows.Forms.Label();
            closeButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // chart: wykres x(t) dokładnie i z symulacji
            //
            chart.AccessibleName = Ui.SolutionPlotTitle;
            chart.Dock = System.Windows.Forms.DockStyle.Fill;
            chart.Location = new System.Drawing.Point(0, 0);
            chart.Name = "chart";
            chart.Size = new System.Drawing.Size(820, 452);
            chart.TabIndex = 0;
            chart.CursorMoved += chart_CursorMoved;
            //
            // readoutLabel: odczyt wartości pod kursorem
            //
            readoutLabel.AccessibleName = Ui.SolutionPlotReadout;
            readoutLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            readoutLabel.Location = new System.Drawing.Point(0, 452);
            readoutLabel.Name = "readoutLabel";
            readoutLabel.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
            readoutLabel.Size = new System.Drawing.Size(820, 30);
            readoutLabel.TabIndex = 1;
            readoutLabel.Text = Ui.SolutionPlotHint;
            //
            // closeButton: przycisk „Zamknij” (Escape)
            //
            closeButton.AccessibleName = Ui.ShortcutHelpClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Dock = System.Windows.Forms.DockStyle.Bottom;
            closeButton.Location = new System.Drawing.Point(0, 482);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(820, 34);
            closeButton.TabIndex = 2;
            closeButton.Text = Ui.ShortcutHelpClose;
            closeButton.UseVisualStyleBackColor = true;
            closeButton.Click += closeButton_Click;
            //
            // SolutionPlotForm: całe okno, tytuł „Wykres rozwiązania”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(820, 516);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(chart);
            Controls.Add(readoutLabel);
            Controls.Add(closeButton);
            // Ramka, położenie i przyciski okna.
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(480, 320);
            Name = "SolutionPlotForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.SolutionPlotTitle;
            // Na końcu układ całego okna.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private BlokLab.WinForms.Plots.LineChartView chart;
        private System.Windows.Forms.Label readoutLabel;
        private System.Windows.Forms.Button closeButton;
    }
}
