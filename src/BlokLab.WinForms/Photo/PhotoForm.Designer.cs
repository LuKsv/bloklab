namespace BlokLab.WinForms.Photo
{
    partial class PhotoForm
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
            headingLabel = new System.Windows.Forms.Label();
            fileRow = new System.Windows.Forms.FlowLayoutPanel();
            optionsRow = new System.Windows.Forms.FlowLayoutPanel();
            improveCheckBox = new System.Windows.Forms.CheckBox();
            straightenCheckBox = new System.Windows.Forms.CheckBox();
            previewCheckBox = new System.Windows.Forms.CheckBox();
            chooseButton = new System.Windows.Forms.Button();
            rotateLeftButton = new System.Windows.Forms.Button();
            rotateRightButton = new System.Windows.Forms.Button();
            pathLabel = new System.Windows.Forms.Label();
            pictureBox = new BlokLab.WinForms.Photo.CropBox();
            uncertainLabel = new System.Windows.Forms.Label();
            uncertainList = new System.Windows.Forms.ListBox();
            consentCheckBox = new System.Windows.Forms.CheckBox();
            // Dalsze kontrolki okna.
            keyLabel = new System.Windows.Forms.Label();
            keyTextBox = new System.Windows.Forms.TextBox();
            buttonsRow = new System.Windows.Forms.FlowLayoutPanel();
            recognizeButton = new System.Windows.Forms.Button();
            cancelButton = new System.Windows.Forms.Button();
            openButton = new System.Windows.Forms.Button();
            confirmButton = new System.Windows.Forms.Button();
            statusLabel = new System.Windows.Forms.Label();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            fileRow.SuspendLayout();
            buttonsRow.SuspendLayout();
            SuspendLayout();
            //
            // headingLabel: etykieta „Wczytaj schemat ze zdjęcia”
            //
            headingLabel.AccessibleName = Ui.PhotoHeading;
            headingLabel.Dock = System.Windows.Forms.DockStyle.Top;
            headingLabel.Location = new System.Drawing.Point(0, 0);
            headingLabel.Name = "headingLabel";
            headingLabel.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            headingLabel.Size = new System.Drawing.Size(760, 48);
            headingLabel.TabIndex = 0;
            headingLabel.Text = Ui.PhotoHeading;
            //
            // fileRow: rząd z wyborem pliku
            //
            // Kontrolki umieszczone w fileRow.
            fileRow.Controls.Add(chooseButton);
            fileRow.Controls.Add(rotateLeftButton);
            fileRow.Controls.Add(rotateRightButton);
            fileRow.Controls.Add(pathLabel);
            // Dalsze ustawienia fileRow: położenie, rozmiar, napisy.
            fileRow.Dock = System.Windows.Forms.DockStyle.Top;
            fileRow.Location = new System.Drawing.Point(0, 48);
            fileRow.Name = "fileRow";
            fileRow.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            fileRow.Size = new System.Drawing.Size(760, 48);
            fileRow.TabIndex = 1;
            //
            // optionsRow: rząd z opcjami poprawiania zdjęcia
            //
            optionsRow.AutoSize = true;
            // Kontrolki umieszczone w optionsRow.
            optionsRow.Controls.Add(improveCheckBox);
            optionsRow.Controls.Add(straightenCheckBox);
            optionsRow.Controls.Add(previewCheckBox);
            // Dalsze ustawienia optionsRow: położenie, rozmiar, napisy.
            optionsRow.Dock = System.Windows.Forms.DockStyle.Top;
            optionsRow.Location = new System.Drawing.Point(0, 96);
            optionsRow.Name = "optionsRow";
            optionsRow.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            optionsRow.Size = new System.Drawing.Size(760, 32);
            optionsRow.TabIndex = 8;
            //
            // improveCheckBox: pole wyboru „Popraw kontrast i tło”
            //
            improveCheckBox.AccessibleName = Ui.PhotoImprove;
            improveCheckBox.AutoSize = true;
            improveCheckBox.Name = "improveCheckBox";
            improveCheckBox.Text = Ui.PhotoImprove;
            improveCheckBox.UseVisualStyleBackColor = true;
            improveCheckBox.CheckedChanged += optionChanged;
            //
            // straightenCheckBox: pole wyboru „Wyprostuj zdjęcie”
            //
            straightenCheckBox.AccessibleName = Ui.PhotoStraighten;
            straightenCheckBox.AutoSize = true;
            straightenCheckBox.Name = "straightenCheckBox";
            straightenCheckBox.Text = Ui.PhotoStraighten;
            straightenCheckBox.UseVisualStyleBackColor = true;
            straightenCheckBox.CheckedChanged += optionChanged;
            //
            // previewCheckBox: pole wyboru „Pokaż, co zostanie wysłane”
            //
            previewCheckBox.AccessibleName = Ui.PhotoPreview;
            previewCheckBox.AutoSize = true;
            previewCheckBox.Name = "previewCheckBox";
            previewCheckBox.Text = Ui.PhotoPreview;
            previewCheckBox.UseVisualStyleBackColor = true;
            previewCheckBox.CheckedChanged += optionChanged;
            //
            // chooseButton: przycisk „Wybierz zdjęcie…”
            //
            chooseButton.AccessibleName = Ui.PhotoChoose;
            chooseButton.Location = new System.Drawing.Point(15, 7);
            chooseButton.Name = "chooseButton";
            chooseButton.Size = new System.Drawing.Size(150, 34);
            chooseButton.TabIndex = 0;
            chooseButton.Text = Ui.PhotoChoose;
            chooseButton.UseVisualStyleBackColor = true;
            chooseButton.Click += chooseButton_Click;
            //
            // rotateLeftButton: przycisk „↶ Obróć w lewo”
            //
            rotateLeftButton.AccessibleName = Ui.PhotoRotateLeft;
            rotateLeftButton.Enabled = false;
            rotateLeftButton.Location = new System.Drawing.Point(171, 7);
            rotateLeftButton.Name = "rotateLeftButton";
            rotateLeftButton.Size = new System.Drawing.Size(130, 34);
            rotateLeftButton.TabIndex = 1;
            rotateLeftButton.Text = Ui.PhotoRotateLeft;
            rotateLeftButton.UseVisualStyleBackColor = true;
            rotateLeftButton.Click += rotateLeftButton_Click;
            //
            // rotateRightButton: przycisk „↷ Obróć w prawo”
            //
            rotateRightButton.AccessibleName = Ui.PhotoRotateRight;
            rotateRightButton.Enabled = false;
            rotateRightButton.Location = new System.Drawing.Point(307, 7);
            rotateRightButton.Name = "rotateRightButton";
            rotateRightButton.Size = new System.Drawing.Size(130, 34);
            rotateRightButton.TabIndex = 2;
            rotateRightButton.Text = Ui.PhotoRotateRight;
            rotateRightButton.UseVisualStyleBackColor = true;
            rotateRightButton.Click += rotateRightButton_Click;
            //
            // pathLabel: etykieta z nazwą pliku zdjęcia
            //
            pathLabel.AutoSize = true;
            pathLabel.Location = new System.Drawing.Point(443, 14);
            pathLabel.Margin = new System.Windows.Forms.Padding(6, 10, 3, 0);
            pathLabel.Name = "pathLabel";
            pathLabel.Size = new System.Drawing.Size(0, 20);
            pathLabel.TabIndex = 3;
            //
            // pictureBox: zdjęcie z przycinaniem (zaznacz część do wysłania)
            //
            pictureBox.AccessibleName = Ui.PhotoHeading;
            pictureBox.Dock = System.Windows.Forms.DockStyle.Fill;
            pictureBox.EmptyText = Ui.PhotoEmpty;
            pictureBox.Location = new System.Drawing.Point(0, 96);
            pictureBox.Name = "pictureBox";
            pictureBox.Size = new System.Drawing.Size(760, 200);
            pictureBox.TabIndex = 2;
            pictureBox.TabStop = false;
            //
            // uncertainLabel: etykieta „Miejsca, których program nie był pewien (kliknij, żeby zaznaczyć…”
            //
            uncertainLabel.AccessibleName = Ui.PhotoUncertainLabel;
            uncertainLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            uncertainLabel.Location = new System.Drawing.Point(0, 296);
            uncertainLabel.Name = "uncertainLabel";
            uncertainLabel.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            uncertainLabel.Size = new System.Drawing.Size(760, 28);
            uncertainLabel.TabIndex = 3;
            uncertainLabel.Text = Ui.PhotoUncertainLabel;
            //
            // uncertainList: lista „Miejsca, których program nie był pewien (kliknij, żeby zaznaczyć…”
            //
            uncertainList.AccessibleName = Ui.PhotoUncertainLabel;
            uncertainList.Dock = System.Windows.Forms.DockStyle.Bottom;
            uncertainList.FormattingEnabled = true;
            uncertainList.IntegralHeight = false;
            uncertainList.Location = new System.Drawing.Point(0, 324);
            uncertainList.Name = "uncertainList";
            uncertainList.Size = new System.Drawing.Size(760, 80);
            uncertainList.TabIndex = 4;
            uncertainList.SelectedIndexChanged += uncertainList_SelectedIndexChanged;
            //
            // consentCheckBox: pole wyboru „Zgadzam się wysłać to zdjęcie do usługi rozpoznawania (API dostawcy…”
            //
            consentCheckBox.AccessibleName = Ui.PhotoConsent;
            consentCheckBox.Dock = System.Windows.Forms.DockStyle.Bottom;
            consentCheckBox.Location = new System.Drawing.Point(0, 404);
            consentCheckBox.Name = "consentCheckBox";
            consentCheckBox.Padding = new System.Windows.Forms.Padding(0, 4, 0, 0);
            consentCheckBox.Size = new System.Drawing.Size(760, 56);
            consentCheckBox.TabIndex = 5;
            consentCheckBox.Text = Ui.PhotoConsent;
            consentCheckBox.UseVisualStyleBackColor = true;
            //
            // keyLabel: etykieta „Klucz API (zapisany tylko na tym koncie Windows, zaszyfrowany):”
            //
            keyLabel.AccessibleName = Ui.PhotoKeyLabel;
            keyLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            keyLabel.Location = new System.Drawing.Point(0, 460);
            keyLabel.Name = "keyLabel";
            keyLabel.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            keyLabel.Size = new System.Drawing.Size(760, 28);
            keyLabel.TabIndex = 6;
            keyLabel.Text = Ui.PhotoKeyLabel;
            //
            // keyTextBox: pole tekstowe „Klucz API (zapisany tylko na tym koncie Windows, zaszyfrowany):”
            //
            keyTextBox.AccessibleName = Ui.PhotoKeyLabel;
            keyTextBox.Dock = System.Windows.Forms.DockStyle.Bottom;
            keyTextBox.Location = new System.Drawing.Point(0, 488);
            keyTextBox.Name = "keyTextBox";
            keyTextBox.Size = new System.Drawing.Size(760, 27);
            keyTextBox.TabIndex = 7;
            keyTextBox.UseSystemPasswordChar = true;
            //
            // buttonsRow: rząd przycisków
            //
            // Kontrolki umieszczone w buttonsRow.
            buttonsRow.Controls.Add(recognizeButton);
            buttonsRow.Controls.Add(cancelButton);
            buttonsRow.Controls.Add(openButton);
            buttonsRow.Controls.Add(confirmButton);
            // Dalsze ustawienia buttonsRow: położenie, rozmiar, napisy.
            buttonsRow.Dock = System.Windows.Forms.DockStyle.Bottom;
            buttonsRow.Location = new System.Drawing.Point(0, 515);
            buttonsRow.Name = "buttonsRow";
            buttonsRow.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            buttonsRow.Size = new System.Drawing.Size(760, 48);
            buttonsRow.TabIndex = 8;
            //
            // recognizeButton: przycisk „Rozpoznaj schemat”
            //
            recognizeButton.AccessibleName = Ui.PhotoRecognize;
            recognizeButton.Enabled = false;
            recognizeButton.Location = new System.Drawing.Point(15, 7);
            recognizeButton.Name = "recognizeButton";
            recognizeButton.Size = new System.Drawing.Size(170, 34);
            recognizeButton.TabIndex = 0;
            recognizeButton.Text = Ui.PhotoRecognize;
            recognizeButton.UseVisualStyleBackColor = true;
            recognizeButton.Click += recognizeButton_Click;
            //
            // cancelButton: przycisk „Anuluj”
            //
            cancelButton.AccessibleName = Ui.PhotoCancel;
            cancelButton.Enabled = false;
            cancelButton.Location = new System.Drawing.Point(191, 7);
            cancelButton.Name = "cancelButton";
            cancelButton.Size = new System.Drawing.Size(110, 34);
            cancelButton.TabIndex = 1;
            cancelButton.Text = Ui.PhotoCancel;
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.Click += cancelButton_Click;
            //
            // confirmButton: przycisk „Zatwierdź zaznaczone”
            //
            confirmButton.AccessibleName = Ui.PhotoConfirm;
            confirmButton.AutoSize = true;
            confirmButton.Location = new System.Drawing.Point(483, 7);
            confirmButton.MaximumSize = new System.Drawing.Size(0, 34);
            confirmButton.MinimumSize = new System.Drawing.Size(150, 34);
            confirmButton.Size = new System.Drawing.Size(170, 34);
            confirmButton.TabIndex = 3;
            confirmButton.Enabled = false;
            confirmButton.Name = "confirmButton";
            confirmButton.Text = Ui.PhotoConfirm;
            confirmButton.UseVisualStyleBackColor = true;
            confirmButton.Click += confirmButton_Click;
            //
            // openButton: przycisk „Otwórz w edytorze”
            //
            openButton.AccessibleName = Ui.PhotoOpenInEditor;
            openButton.Enabled = false;
            openButton.Location = new System.Drawing.Point(307, 7);
            openButton.Name = "openButton";
            openButton.Size = new System.Drawing.Size(170, 34);
            openButton.TabIndex = 2;
            openButton.Text = Ui.PhotoOpenInEditor;
            openButton.UseVisualStyleBackColor = true;
            openButton.Click += openButton_Click;
            //
            // statusLabel: etykieta ze stanem rozpoznawania
            //
            statusLabel.AccessibleRole = System.Windows.Forms.AccessibleRole.Alert;
            statusLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            statusLabel.Location = new System.Drawing.Point(0, 563);
            statusLabel.Name = "statusLabel";
            statusLabel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 8);
            statusLabel.Size = new System.Drawing.Size(760, 56);
            statusLabel.TabIndex = 9;
            statusLabel.Text = Ui.PhotoStatusReady;
            //
            // PhotoForm: całe okno, tytuł „Schemat ze zdjęcia · BlokLab”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            ClientSize = new System.Drawing.Size(760, 700);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(pictureBox);
            Controls.Add(uncertainLabel);
            Controls.Add(uncertainList);
            Controls.Add(consentCheckBox);
            Controls.Add(keyLabel);
            Controls.Add(keyTextBox);
            Controls.Add(buttonsRow);
            Controls.Add(statusLabel);
            Controls.Add(optionsRow);
            Controls.Add(fileRow);
            Controls.Add(headingLabel);
            // Dalsze ustawienia okna.
            MinimumSize = new System.Drawing.Size(600, 620);
            Name = "PhotoForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.PhotoPageTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            optionsRow.ResumeLayout(false);
            optionsRow.PerformLayout();
            fileRow.ResumeLayout(false);
            fileRow.PerformLayout();
            buttonsRow.ResumeLayout(false);
            // Na końcu układ całego okna.
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.FlowLayoutPanel fileRow;
        private System.Windows.Forms.FlowLayoutPanel optionsRow;
        private System.Windows.Forms.CheckBox improveCheckBox;
        private System.Windows.Forms.CheckBox straightenCheckBox;
        private System.Windows.Forms.CheckBox previewCheckBox;
        private System.Windows.Forms.Button chooseButton;
        private System.Windows.Forms.Button rotateLeftButton;
        private System.Windows.Forms.Button rotateRightButton;
        private System.Windows.Forms.Label pathLabel;
        private BlokLab.WinForms.Photo.CropBox pictureBox;
        private System.Windows.Forms.Label uncertainLabel;
        private System.Windows.Forms.ListBox uncertainList;
        private System.Windows.Forms.CheckBox consentCheckBox;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Label keyLabel;
        private System.Windows.Forms.TextBox keyTextBox;
        private System.Windows.Forms.FlowLayoutPanel buttonsRow;
        private System.Windows.Forms.Button recognizeButton;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.Button openButton;
        private System.Windows.Forms.Button confirmButton;
        private System.Windows.Forms.Label statusLabel;
    }
}
