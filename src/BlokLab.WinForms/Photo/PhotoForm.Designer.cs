namespace BlokLab.WinForms.Photo
{
    partial class PhotoForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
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
            keyLabel = new System.Windows.Forms.Label();
            keyTextBox = new System.Windows.Forms.TextBox();
            buttonsRow = new System.Windows.Forms.FlowLayoutPanel();
            recognizeButton = new System.Windows.Forms.Button();
            cancelButton = new System.Windows.Forms.Button();
            openButton = new System.Windows.Forms.Button();
            confirmButton = new System.Windows.Forms.Button();
            statusLabel = new System.Windows.Forms.Label();
            fileRow.SuspendLayout();
            buttonsRow.SuspendLayout();
            SuspendLayout();
            //
            // headingLabel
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
            // fileRow
            //
            fileRow.Controls.Add(chooseButton);
            fileRow.Controls.Add(rotateLeftButton);
            fileRow.Controls.Add(rotateRightButton);
            fileRow.Controls.Add(pathLabel);
            fileRow.Dock = System.Windows.Forms.DockStyle.Top;
            fileRow.Location = new System.Drawing.Point(0, 48);
            fileRow.Name = "fileRow";
            fileRow.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            fileRow.Size = new System.Drawing.Size(760, 48);
            fileRow.TabIndex = 1;
            //
            // optionsRow
            //
            optionsRow.AutoSize = true;
            optionsRow.Controls.Add(improveCheckBox);
            optionsRow.Controls.Add(straightenCheckBox);
            optionsRow.Controls.Add(previewCheckBox);
            optionsRow.Dock = System.Windows.Forms.DockStyle.Top;
            optionsRow.Location = new System.Drawing.Point(0, 96);
            optionsRow.Name = "optionsRow";
            optionsRow.Padding = new System.Windows.Forms.Padding(0, 0, 0, 0);
            optionsRow.Size = new System.Drawing.Size(760, 32);
            optionsRow.TabIndex = 8;
            //
            // improveCheckBox
            //
            improveCheckBox.AccessibleName = Ui.PhotoImprove;
            improveCheckBox.AutoSize = true;
            improveCheckBox.Name = "improveCheckBox";
            improveCheckBox.Text = Ui.PhotoImprove;
            improveCheckBox.UseVisualStyleBackColor = true;
            improveCheckBox.CheckedChanged += optionChanged;
            //
            // straightenCheckBox
            //
            straightenCheckBox.AccessibleName = Ui.PhotoStraighten;
            straightenCheckBox.AutoSize = true;
            straightenCheckBox.Name = "straightenCheckBox";
            straightenCheckBox.Text = Ui.PhotoStraighten;
            straightenCheckBox.UseVisualStyleBackColor = true;
            straightenCheckBox.CheckedChanged += optionChanged;
            //
            // previewCheckBox
            //
            previewCheckBox.AccessibleName = Ui.PhotoPreview;
            previewCheckBox.AutoSize = true;
            previewCheckBox.Name = "previewCheckBox";
            previewCheckBox.Text = Ui.PhotoPreview;
            previewCheckBox.UseVisualStyleBackColor = true;
            previewCheckBox.CheckedChanged += optionChanged;
            //
            // chooseButton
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
            // rotateLeftButton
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
            // rotateRightButton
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
            // pathLabel
            //
            pathLabel.AutoSize = true;
            pathLabel.Location = new System.Drawing.Point(443, 14);
            pathLabel.Margin = new System.Windows.Forms.Padding(6, 10, 3, 0);
            pathLabel.Name = "pathLabel";
            pathLabel.Size = new System.Drawing.Size(0, 20);
            pathLabel.TabIndex = 3;
            //
            // pictureBox
            //
            pictureBox.AccessibleName = Ui.PhotoHeading;
            pictureBox.AllowDrop = true;
            pictureBox.Dock = System.Windows.Forms.DockStyle.Fill;
            pictureBox.EmptyText = Ui.PhotoEmpty;
            pictureBox.Location = new System.Drawing.Point(0, 96);
            pictureBox.Name = "pictureBox";
            pictureBox.Size = new System.Drawing.Size(760, 200);
            pictureBox.TabIndex = 2;
            pictureBox.TabStop = false;
            //
            // uncertainLabel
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
            // uncertainList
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
            // consentCheckBox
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
            // keyLabel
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
            // keyTextBox
            //
            keyTextBox.AccessibleName = Ui.PhotoKeyLabel;
            keyTextBox.Dock = System.Windows.Forms.DockStyle.Bottom;
            keyTextBox.Location = new System.Drawing.Point(0, 488);
            keyTextBox.Name = "keyTextBox";
            keyTextBox.Size = new System.Drawing.Size(760, 27);
            keyTextBox.TabIndex = 7;
            keyTextBox.UseSystemPasswordChar = true;
            //
            // buttonsRow
            //
            buttonsRow.Controls.Add(recognizeButton);
            buttonsRow.Controls.Add(cancelButton);
            buttonsRow.Controls.Add(openButton);
            buttonsRow.Controls.Add(confirmButton);
            buttonsRow.Dock = System.Windows.Forms.DockStyle.Bottom;
            buttonsRow.Location = new System.Drawing.Point(0, 515);
            buttonsRow.Name = "buttonsRow";
            buttonsRow.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            buttonsRow.Size = new System.Drawing.Size(760, 48);
            buttonsRow.TabIndex = 8;
            //
            // recognizeButton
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
            // cancelButton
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
            // confirmButton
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
            // openButton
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
            // statusLabel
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
            // PhotoForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            ClientSize = new System.Drawing.Size(760, 700);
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
            MinimumSize = new System.Drawing.Size(600, 620);
            Name = "PhotoForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.PhotoPageTitle;
            optionsRow.ResumeLayout(false);
            optionsRow.PerformLayout();
            fileRow.ResumeLayout(false);
            fileRow.PerformLayout();
            buttonsRow.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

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
