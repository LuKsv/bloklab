namespace BlokLab.WinForms.Formulas
{
    partial class FormulaPreviewForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            list = new System.Windows.Forms.FlowLayoutPanel();
            SuspendLayout();
            //
            // list
            //
            list.AutoScroll = true;
            list.Dock = System.Windows.Forms.DockStyle.Fill;
            list.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            list.Location = new System.Drawing.Point(0, 0);
            list.Name = "list";
            list.Size = new System.Drawing.Size(760, 640);
            list.TabIndex = 0;
            list.WrapContents = false;
            //
            // FormulaPreviewForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(760, 640);
            Controls.Add(list);
            Name = "FormulaPreviewForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.FormulaPreviewTitle;
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.FlowLayoutPanel list;
    }
}
