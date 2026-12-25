namespace BlokLab.WinForms.Help
{
    partial class ShortcutHelpForm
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
            shortcutList = new System.Windows.Forms.ListView();
            keysColumn = new System.Windows.Forms.ColumnHeader();
            actionColumn = new System.Windows.Forms.ColumnHeader();
            bottomPanel = new System.Windows.Forms.Panel();
            noteLabel = new System.Windows.Forms.Label();
            closeButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            bottomPanel.SuspendLayout();
            SuspendLayout();
            //
            // searchBox: pole tekstowe „Szukaj skrótu”
            //
            searchBox.AccessibleName = Ui.ShortcutHelpSearch;
            searchBox.Dock = System.Windows.Forms.DockStyle.Top;
            searchBox.Location = new System.Drawing.Point(0, 0);
            searchBox.Name = "searchBox";
            searchBox.PlaceholderText = Ui.ShortcutHelpSearch;
            searchBox.Size = new System.Drawing.Size(560, 27);
            searchBox.TabIndex = 0;
            searchBox.TextChanged += searchBox_TextChanged;
            //
            // shortcutList: lista „Skróty klawiszowe”
            //
            shortcutList.AccessibleName = Ui.ShortcutHelpTitle;
            shortcutList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { keysColumn, actionColumn });
            shortcutList.Dock = System.Windows.Forms.DockStyle.Fill;
            shortcutList.FullRowSelect = true;
            shortcutList.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            shortcutList.Location = new System.Drawing.Point(0, 27);
            shortcutList.MultiSelect = false;
            shortcutList.Name = "shortcutList";
            shortcutList.Size = new System.Drawing.Size(560, 353);
            shortcutList.TabIndex = 1;
            shortcutList.UseCompatibleStateImageBehavior = false;
            shortcutList.View = System.Windows.Forms.View.Details;
            //
            // keysColumn: kolumna listy „Klawisze”
            //
            keysColumn.Text = Ui.ShortcutHelpKeysColumn;
            keysColumn.Width = 190;
            //
            // actionColumn: kolumna listy „Czynność”
            //
            actionColumn.Text = Ui.ShortcutHelpActionColumn;
            actionColumn.Width = 340;
            //
            // bottomPanel: dolny panel z przyciskiem
            //
            // Kontrolki umieszczone w bottomPanel.
            bottomPanel.Controls.Add(noteLabel);
            bottomPanel.Controls.Add(closeButton);
            // Dalsze ustawienia bottomPanel: położenie, rozmiar, napisy.
            bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            bottomPanel.Location = new System.Drawing.Point(0, 380);
            bottomPanel.Name = "bottomPanel";
            bottomPanel.Padding = new System.Windows.Forms.Padding(8);
            bottomPanel.Size = new System.Drawing.Size(560, 70);
            bottomPanel.TabIndex = 2;
            //
            // noteLabel: etykieta „Skróty nie działają, gdy kursor jest w polu tekstowym. Skróty płótna…”
            //
            noteLabel.AccessibleName = Ui.ShortcutHelpNote;
            noteLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            noteLabel.Location = new System.Drawing.Point(8, 8);
            noteLabel.Name = "noteLabel";
            noteLabel.Size = new System.Drawing.Size(436, 54);
            noteLabel.TabIndex = 0;
            noteLabel.Text = Ui.ShortcutHelpNote;
            //
            // closeButton: przycisk „Zamknij”
            //
            closeButton.AccessibleName = Ui.ShortcutHelpClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Anchor = System.Windows.Forms.AnchorStyles.Right;
            closeButton.Location = new System.Drawing.Point(452, 18);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(100, 34);
            closeButton.TabIndex = 1;
            closeButton.Text = Ui.ShortcutHelpClose;
            closeButton.UseVisualStyleBackColor = true;
            //
            // ShortcutHelpForm: całe okno, tytuł „Skróty klawiszowe”
            //
            AcceptButton = closeButton;
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(560, 450);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(shortcutList);
            Controls.Add(searchBox);
            Controls.Add(bottomPanel);
            // Ramka, położenie i przyciski okna.
            KeyPreview = true;
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(420, 320);
            Name = "ShortcutHelpForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.ShortcutHelpTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            bottomPanel.ResumeLayout(false);
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.TextBox searchBox;
        private System.Windows.Forms.ListView shortcutList;
        private System.Windows.Forms.ColumnHeader keysColumn;
        private System.Windows.Forms.ColumnHeader actionColumn;
        private System.Windows.Forms.Panel bottomPanel;
        private System.Windows.Forms.Label noteLabel;
        private System.Windows.Forms.Button closeButton;
    }
}
