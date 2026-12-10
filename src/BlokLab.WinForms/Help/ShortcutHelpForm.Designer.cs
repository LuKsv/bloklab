namespace BlokLab.WinForms.Help
{
    partial class ShortcutHelpForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            shortcutList = new System.Windows.Forms.ListView();
            keysColumn = new System.Windows.Forms.ColumnHeader();
            actionColumn = new System.Windows.Forms.ColumnHeader();
            bottomPanel = new System.Windows.Forms.Panel();
            noteLabel = new System.Windows.Forms.Label();
            closeButton = new System.Windows.Forms.Button();
            bottomPanel.SuspendLayout();
            SuspendLayout();
            //
            // shortcutList
            //
            shortcutList.AccessibleName = Ui.ShortcutHelpTitle;
            shortcutList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { keysColumn, actionColumn });
            shortcutList.Dock = System.Windows.Forms.DockStyle.Fill;
            shortcutList.FullRowSelect = true;
            shortcutList.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            shortcutList.Location = new System.Drawing.Point(0, 0);
            shortcutList.MultiSelect = false;
            shortcutList.Name = "shortcutList";
            shortcutList.Size = new System.Drawing.Size(560, 380);
            shortcutList.TabIndex = 0;
            shortcutList.UseCompatibleStateImageBehavior = false;
            shortcutList.View = System.Windows.Forms.View.Details;
            //
            // keysColumn
            //
            keysColumn.Text = Ui.ShortcutHelpKeysColumn;
            keysColumn.Width = 190;
            //
            // actionColumn
            //
            actionColumn.Text = Ui.ShortcutHelpActionColumn;
            actionColumn.Width = 340;
            //
            // bottomPanel
            //
            bottomPanel.Controls.Add(noteLabel);
            bottomPanel.Controls.Add(closeButton);
            bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            bottomPanel.Location = new System.Drawing.Point(0, 380);
            bottomPanel.Name = "bottomPanel";
            bottomPanel.Padding = new System.Windows.Forms.Padding(8);
            bottomPanel.Size = new System.Drawing.Size(560, 70);
            bottomPanel.TabIndex = 1;
            //
            // noteLabel
            //
            noteLabel.AccessibleName = Ui.ShortcutHelpNote;
            noteLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            noteLabel.Location = new System.Drawing.Point(8, 8);
            noteLabel.Name = "noteLabel";
            noteLabel.Size = new System.Drawing.Size(444, 54);
            noteLabel.TabIndex = 0;
            noteLabel.Text = Ui.ShortcutHelpNote;
            //
            // closeButton
            //
            closeButton.AccessibleName = Ui.ShortcutHelpClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Dock = System.Windows.Forms.DockStyle.Right;
            closeButton.Location = new System.Drawing.Point(452, 8);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(100, 54);
            closeButton.TabIndex = 1;
            closeButton.Text = Ui.ShortcutHelpClose;
            closeButton.UseVisualStyleBackColor = true;
            //
            // ShortcutHelpForm
            //
            AcceptButton = closeButton;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(560, 450);
            Controls.Add(shortcutList);
            Controls.Add(bottomPanel);
            KeyPreview = true;
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(420, 320);
            Name = "ShortcutHelpForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.ShortcutHelpTitle;
            bottomPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.ListView shortcutList;
        private System.Windows.Forms.ColumnHeader keysColumn;
        private System.Windows.Forms.ColumnHeader actionColumn;
        private System.Windows.Forms.Panel bottomPanel;
        private System.Windows.Forms.Label noteLabel;
        private System.Windows.Forms.Button closeButton;
    }
}
