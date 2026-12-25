namespace BlokLab.WinForms.Formulas
{
    partial class FormulaPreviewForm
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
            list = new System.Windows.Forms.FlowLayoutPanel();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // list: panel układający podglądy wzorów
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
            // FormulaPreviewForm: całe okno, tytuł „BlokLab: podgląd wzorów”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(760, 640);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(list);
            // Dalsze ustawienia okna.
            Name = "FormulaPreviewForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.FormulaPreviewTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.FlowLayoutPanel list;
    }
}
