namespace BlokLab.WinForms.Pages
{
    partial class ExpressionForm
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
            expressionPage = new BlokLab.WinForms.Pages.ExpressionPage();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // expressionPage: strona wzoru (pole, przykłady, podgląd)
            //
            expressionPage.Dock = System.Windows.Forms.DockStyle.Fill;
            expressionPage.Location = new System.Drawing.Point(0, 0);
            expressionPage.Name = "expressionPage";
            expressionPage.Size = new System.Drawing.Size(760, 600);
            expressionPage.TabIndex = 0;
            //
            // ExpressionForm: całe okno, tytuł „Wyrażenie · BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(760, 600);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(expressionPage);
            // Dalsze ustawienia okna.
            MinimumSize = new System.Drawing.Size(480, 360);
            Name = "ExpressionForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.ExpressionPageTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private BlokLab.WinForms.Pages.ExpressionPage expressionPage;
    }
}
