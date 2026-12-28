namespace BlokLab.WinForms.Laplace
{
    partial class TransformTableForm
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
            entryList = new System.Windows.Forms.ListView();
            labelColumn = new System.Windows.Forms.ColumnHeader();
            nameColumn = new System.Windows.Forms.ColumnHeader();
            originalColumn = new System.Windows.Forms.ColumnHeader();
            transformColumn = new System.Windows.Forms.ColumnHeader();
            closeButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // searchBox: pole „Szukaj w tablicy (np. sinus, opóźnienie)”
            //
            searchBox.AccessibleName = Ui.TransformTableSearch;
            searchBox.Dock = System.Windows.Forms.DockStyle.Top;
            searchBox.Location = new System.Drawing.Point(0, 0);
            searchBox.Name = "searchBox";
            searchBox.PlaceholderText = Ui.TransformTableSearch;
            searchBox.Size = new System.Drawing.Size(760, 27);
            searchBox.TabIndex = 0;
            searchBox.TextChanged += searchBox_TextChanged;
            //
            // entryList: lista pozycji tablicy T1… i własności W1…
            //
            entryList.AccessibleName = Ui.TransformTableTitle;
            entryList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { labelColumn, nameColumn, originalColumn, transformColumn });
            entryList.Dock = System.Windows.Forms.DockStyle.Fill;
            entryList.FullRowSelect = true;
            entryList.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            entryList.HideSelection = false;
            entryList.Location = new System.Drawing.Point(0, 27);
            entryList.MultiSelect = false;
            entryList.Name = "entryList";
            entryList.Size = new System.Drawing.Size(760, 433);
            entryList.TabIndex = 1;
            entryList.UseCompatibleStateImageBehavior = false;
            entryList.View = System.Windows.Forms.View.Details;
            //
            // labelColumn, nameColumn, originalColumn, transformColumn: kolumny listy
            //
            labelColumn.Text = Ui.TransformTableLabelColumn;
            labelColumn.Width = 60;
            nameColumn.Text = Ui.TransformTableNameColumn;
            nameColumn.Width = 190;
            originalColumn.Text = Ui.TransformTableOriginalColumn;
            originalColumn.Width = 230;
            transformColumn.Text = Ui.TransformTableTransformColumn;
            transformColumn.Width = 260;
            //
            // closeButton: przycisk „Zamknij” (Escape)
            //
            closeButton.AccessibleName = Ui.ShortcutHelpClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Dock = System.Windows.Forms.DockStyle.Bottom;
            closeButton.Location = new System.Drawing.Point(0, 460);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(760, 34);
            closeButton.TabIndex = 2;
            closeButton.Text = Ui.ShortcutHelpClose;
            closeButton.UseVisualStyleBackColor = true;
            closeButton.Click += closeButton_Click;
            //
            // TransformTableForm: całe okno, tytuł „Tablica transformat”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(760, 494);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(entryList);
            Controls.Add(searchBox);
            Controls.Add(closeButton);
            // Ramka, położenie i przyciski okna.
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(480, 320);
            Name = "TransformTableForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.TransformTableTitle;
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.TextBox searchBox;
        private System.Windows.Forms.ListView entryList;
        private System.Windows.Forms.ColumnHeader labelColumn;
        private System.Windows.Forms.ColumnHeader nameColumn;
        private System.Windows.Forms.ColumnHeader originalColumn;
        private System.Windows.Forms.ColumnHeader transformColumn;
        private System.Windows.Forms.Button closeButton;
    }
}
