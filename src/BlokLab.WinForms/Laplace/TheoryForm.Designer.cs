namespace BlokLab.WinForms.Laplace
{
    partial class TheoryForm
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
            searchBox = new System.Windows.Forms.TextBox();
            split = new System.Windows.Forms.SplitContainer();
            sectionList = new System.Windows.Forms.ListBox();
            contentPanel = new System.Windows.Forms.Panel();
            tableButton = new System.Windows.Forms.Button();
            closeButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            ((System.ComponentModel.ISupportInitialize)split).BeginInit();
            // Wstrzymujemy układ lewej części.
            split.Panel1.SuspendLayout();
            // Wstrzymujemy układ prawej części.
            split.Panel2.SuspendLayout();
            // Wstrzymujemy układ dzielnika.
            split.SuspendLayout();
            // Wstrzymujemy układ okna.
            SuspendLayout();
            //
            // searchBox: pole „Szukaj w teorii (np. residuum, splot, pochodna)”
            //
            searchBox.AccessibleName = Ui.TheorySearch;
            searchBox.Dock = System.Windows.Forms.DockStyle.Top;
            searchBox.Location = new System.Drawing.Point(0, 0);
            searchBox.Name = "searchBox";
            searchBox.PlaceholderText = Ui.TheorySearch;
            searchBox.Size = new System.Drawing.Size(900, 27);
            searchBox.TabIndex = 0;
            searchBox.TextChanged += searchBox_TextChanged;
            //
            // split: spis treści po lewej, rozdział po prawej
            //
            split.Dock = System.Windows.Forms.DockStyle.Fill;
            split.Location = new System.Drawing.Point(0, 27);
            split.Name = "split";
            // Lewa część: spis treści.
            split.Panel1.Controls.Add(sectionList);
            // Prawa część: treść rozdziału.
            split.Panel2.Controls.Add(contentPanel);
            split.Size = new System.Drawing.Size(900, 499);
            split.SplitterDistance = 260;
            split.TabIndex = 1;
            //
            // sectionList: spis treści (rozdziały kompendium)
            //
            sectionList.AccessibleName = Ui.TheoryContents;
            sectionList.Dock = System.Windows.Forms.DockStyle.Fill;
            sectionList.IntegralHeight = false;
            sectionList.Location = new System.Drawing.Point(0, 0);
            sectionList.Name = "sectionList";
            sectionList.Size = new System.Drawing.Size(260, 499);
            sectionList.TabIndex = 0;
            sectionList.SelectedIndexChanged += sectionList_SelectedIndexChanged;
            //
            // contentPanel: wzory i wyprowadzenia wybranego rozdziału
            //
            contentPanel.AccessibleName = Ui.TheoryChapter;
            contentPanel.AutoScroll = true;
            contentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            contentPanel.Location = new System.Drawing.Point(0, 0);
            contentPanel.Name = "contentPanel";
            contentPanel.Size = new System.Drawing.Size(636, 499);
            contentPanel.TabIndex = 0;
            contentPanel.Resize += contentPanel_Resize;
            //
            // tableButton: przycisk „Tablica transformat (F2)”
            //
            tableButton.AccessibleName = Ui.TheoryOpenTable;
            tableButton.Dock = System.Windows.Forms.DockStyle.Bottom;
            tableButton.Location = new System.Drawing.Point(0, 526);
            tableButton.Name = "tableButton";
            tableButton.Size = new System.Drawing.Size(900, 34);
            tableButton.TabIndex = 2;
            tableButton.Text = Ui.TheoryOpenTable;
            tableButton.UseVisualStyleBackColor = true;
            tableButton.Click += tableButton_Click;
            //
            // closeButton: przycisk „Zamknij” (Escape)
            //
            closeButton.AccessibleName = Ui.ShortcutHelpClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Dock = System.Windows.Forms.DockStyle.Bottom;
            closeButton.Location = new System.Drawing.Point(0, 560);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(900, 34);
            closeButton.TabIndex = 3;
            closeButton.Text = Ui.ShortcutHelpClose;
            closeButton.UseVisualStyleBackColor = true;
            closeButton.Click += closeButton_Click;
            //
            // TheoryForm: całe okno, tytuł „Teoria transformaty Laplace’a”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(900, 594);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(split);
            Controls.Add(searchBox);
            Controls.Add(tableButton);
            Controls.Add(closeButton);
            // Ramka, położenie i przyciski okna.
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(600, 400);
            Name = "TheoryForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.TheoryTitle;
            // Wznawiamy układ lewej części.
            split.Panel1.ResumeLayout(false);
            // Wznawiamy układ prawej części.
            split.Panel2.ResumeLayout(false);
            // Koniec inicjalizacji dzielnika.
            ((System.ComponentModel.ISupportInitialize)split).EndInit();
            // Wznawiamy układ dzielnika.
            split.ResumeLayout(false);
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.TextBox searchBox;
        private System.Windows.Forms.SplitContainer split;
        private System.Windows.Forms.ListBox sectionList;
        private System.Windows.Forms.Panel contentPanel;
        private System.Windows.Forms.Button tableButton;
        private System.Windows.Forms.Button closeButton;
    }
}
