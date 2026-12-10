namespace BlokLab.WinForms.Pages
{
    partial class ExpressionForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            expressionPage = new BlokLab.WinForms.Pages.ExpressionPage();
            SuspendLayout();
            //
            // expressionPage
            //
            expressionPage.Dock = System.Windows.Forms.DockStyle.Fill;
            expressionPage.Location = new System.Drawing.Point(0, 0);
            expressionPage.Name = "expressionPage";
            expressionPage.Size = new System.Drawing.Size(760, 600);
            expressionPage.TabIndex = 0;
            //
            // ExpressionForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(760, 600);
            Controls.Add(expressionPage);
            MinimumSize = new System.Drawing.Size(480, 360);
            Name = "ExpressionForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.ExpressionPageTitle;
            ResumeLayout(false);
        }

        #endregion

        private BlokLab.WinForms.Pages.ExpressionPage expressionPage;
    }
}
