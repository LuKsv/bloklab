namespace BlokLab.WinForms.Settings
{
    partial class SettingsForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            resetButton = new System.Windows.Forms.Button();
            closeButton = new System.Windows.Forms.Button();
            gridCheckBox = new System.Windows.Forms.CheckBox();
            animationsGroup = new System.Windows.Forms.GroupBox();
            startGroup = new System.Windows.Forms.GroupBox();
            alwaysSectionCheckBox = new System.Windows.Forms.CheckBox();
            animationsCheckBox = new System.Windows.Forms.CheckBox();
            gridGroup = new System.Windows.Forms.GroupBox();
            themeGroup = new System.Windows.Forms.GroupBox();
            sumGroup = new System.Windows.Forms.GroupBox();
            separatorGroup = new System.Windows.Forms.GroupBox();
            numbersGroup = new System.Windows.Forms.GroupBox();
            themeSystemRadio = new System.Windows.Forms.RadioButton();
            themeLightRadio = new System.Windows.Forms.RadioButton();
            themeDarkRadio = new System.Windows.Forms.RadioButton();
            sumSignsRadio = new System.Windows.Forms.RadioButton();
            sumFilledRadio = new System.Windows.Forms.RadioButton();
            separatorCommaRadio = new System.Windows.Forms.RadioButton();
            separatorDotRadio = new System.Windows.Forms.RadioButton();
            numbersFractionsRadio = new System.Windows.Forms.RadioButton();
            numbersDecimalsRadio = new System.Windows.Forms.RadioButton();
            SuspendLayout();
            //
            // themeGroup
            //
            themeGroup.AccessibleName = Ui.ThemeLabel;
            themeGroup.Controls.Add(themeSystemRadio);
            themeGroup.Controls.Add(themeLightRadio);
            themeGroup.Controls.Add(themeDarkRadio);
            themeGroup.Location = new System.Drawing.Point(12, 12);
            themeGroup.Name = "themeGroup";
            themeGroup.Size = new System.Drawing.Size(336, 110);
            themeGroup.TabIndex = 0;
            themeGroup.TabStop = false;
            themeGroup.Text = Ui.ThemeLabel;
            //
            // sumGroup
            //
            sumGroup.AccessibleName = Ui.SettingsSumStyle;
            sumGroup.Controls.Add(sumSignsRadio);
            sumGroup.Controls.Add(sumFilledRadio);
            sumGroup.Location = new System.Drawing.Point(12, 126);
            sumGroup.Name = "sumGroup";
            sumGroup.Size = new System.Drawing.Size(336, 86);
            sumGroup.TabIndex = 1;
            sumGroup.TabStop = false;
            sumGroup.Text = Ui.SettingsSumStyle;
            //
            // separatorGroup
            //
            separatorGroup.AccessibleName = Ui.SettingsSeparator;
            separatorGroup.Controls.Add(separatorCommaRadio);
            separatorGroup.Controls.Add(separatorDotRadio);
            separatorGroup.Location = new System.Drawing.Point(12, 216);
            separatorGroup.Name = "separatorGroup";
            separatorGroup.Size = new System.Drawing.Size(336, 86);
            separatorGroup.TabIndex = 2;
            separatorGroup.TabStop = false;
            separatorGroup.Text = Ui.SettingsSeparator;
            //
            // numbersGroup
            //
            numbersGroup.AccessibleName = Ui.SettingsNumbers;
            numbersGroup.Controls.Add(numbersFractionsRadio);
            numbersGroup.Controls.Add(numbersDecimalsRadio);
            numbersGroup.Location = new System.Drawing.Point(12, 306);
            numbersGroup.Name = "numbersGroup";
            numbersGroup.Size = new System.Drawing.Size(336, 86);
            numbersGroup.TabIndex = 3;
            numbersGroup.TabStop = false;
            numbersGroup.Text = Ui.SettingsNumbers;
            //
            // themeSystemRadio
            //
            themeSystemRadio.AccessibleName = Ui.ThemeSystem;
            themeSystemRadio.AutoSize = true;
            themeSystemRadio.Location = new System.Drawing.Point(12, 22);
            themeSystemRadio.Name = "themeSystemRadio";
            themeSystemRadio.Size = new System.Drawing.Size(300, 22);
            themeSystemRadio.TabIndex = 0;
            themeSystemRadio.Text = Ui.ThemeSystem;
            themeSystemRadio.UseVisualStyleBackColor = true;
            themeSystemRadio.CheckedChanged += themeRadio_CheckedChanged;
            //
            // themeLightRadio
            //
            themeLightRadio.AccessibleName = Ui.ThemeLight;
            themeLightRadio.AutoSize = true;
            themeLightRadio.Location = new System.Drawing.Point(12, 46);
            themeLightRadio.Name = "themeLightRadio";
            themeLightRadio.Size = new System.Drawing.Size(300, 22);
            themeLightRadio.TabIndex = 1;
            themeLightRadio.Text = Ui.ThemeLight;
            themeLightRadio.UseVisualStyleBackColor = true;
            themeLightRadio.CheckedChanged += themeRadio_CheckedChanged;
            //
            // themeDarkRadio
            //
            themeDarkRadio.AccessibleName = Ui.ThemeDark;
            themeDarkRadio.AutoSize = true;
            themeDarkRadio.Location = new System.Drawing.Point(12, 70);
            themeDarkRadio.Name = "themeDarkRadio";
            themeDarkRadio.Size = new System.Drawing.Size(300, 22);
            themeDarkRadio.TabIndex = 2;
            themeDarkRadio.Text = Ui.ThemeDark;
            themeDarkRadio.UseVisualStyleBackColor = true;
            themeDarkRadio.CheckedChanged += themeRadio_CheckedChanged;
            //
            // sumSignsRadio
            //
            sumSignsRadio.AccessibleName = Ui.SettingsSumSigns;
            sumSignsRadio.AutoSize = true;
            sumSignsRadio.Location = new System.Drawing.Point(12, 22);
            sumSignsRadio.Name = "sumSignsRadio";
            sumSignsRadio.Size = new System.Drawing.Size(300, 22);
            sumSignsRadio.TabIndex = 0;
            sumSignsRadio.Text = Ui.SettingsSumSigns;
            sumSignsRadio.UseVisualStyleBackColor = true;
            sumSignsRadio.CheckedChanged += sumRadio_CheckedChanged;
            //
            // sumFilledRadio
            //
            sumFilledRadio.AccessibleName = Ui.SettingsSumFilled;
            sumFilledRadio.AutoSize = true;
            sumFilledRadio.Location = new System.Drawing.Point(12, 46);
            sumFilledRadio.Name = "sumFilledRadio";
            sumFilledRadio.Size = new System.Drawing.Size(300, 22);
            sumFilledRadio.TabIndex = 1;
            sumFilledRadio.Text = Ui.SettingsSumFilled;
            sumFilledRadio.UseVisualStyleBackColor = true;
            sumFilledRadio.CheckedChanged += sumRadio_CheckedChanged;
            //
            // separatorCommaRadio
            //
            separatorCommaRadio.AccessibleName = Ui.SettingsSeparatorComma;
            separatorCommaRadio.AutoSize = true;
            separatorCommaRadio.Location = new System.Drawing.Point(12, 22);
            separatorCommaRadio.Name = "separatorCommaRadio";
            separatorCommaRadio.Size = new System.Drawing.Size(300, 22);
            separatorCommaRadio.TabIndex = 0;
            separatorCommaRadio.Text = Ui.SettingsSeparatorComma;
            separatorCommaRadio.UseVisualStyleBackColor = true;
            separatorCommaRadio.CheckedChanged += separatorRadio_CheckedChanged;
            //
            // separatorDotRadio
            //
            separatorDotRadio.AccessibleName = Ui.SettingsSeparatorDot;
            separatorDotRadio.AutoSize = true;
            separatorDotRadio.Location = new System.Drawing.Point(12, 46);
            separatorDotRadio.Name = "separatorDotRadio";
            separatorDotRadio.Size = new System.Drawing.Size(300, 22);
            separatorDotRadio.TabIndex = 1;
            separatorDotRadio.Text = Ui.SettingsSeparatorDot;
            separatorDotRadio.UseVisualStyleBackColor = true;
            separatorDotRadio.CheckedChanged += separatorRadio_CheckedChanged;
            //
            // numbersFractionsRadio
            //
            numbersFractionsRadio.AccessibleName = Ui.NumericNumbersFractions;
            numbersFractionsRadio.AutoSize = true;
            numbersFractionsRadio.Location = new System.Drawing.Point(12, 22);
            numbersFractionsRadio.Name = "numbersFractionsRadio";
            numbersFractionsRadio.Size = new System.Drawing.Size(300, 22);
            numbersFractionsRadio.TabIndex = 0;
            numbersFractionsRadio.Text = Ui.NumericNumbersFractions;
            numbersFractionsRadio.UseVisualStyleBackColor = true;
            numbersFractionsRadio.CheckedChanged += numbersRadio_CheckedChanged;
            //
            // numbersDecimalsRadio
            //
            numbersDecimalsRadio.AccessibleName = Ui.NumericNumbersDecimals;
            numbersDecimalsRadio.AutoSize = true;
            numbersDecimalsRadio.Location = new System.Drawing.Point(12, 46);
            numbersDecimalsRadio.Name = "numbersDecimalsRadio";
            numbersDecimalsRadio.Size = new System.Drawing.Size(300, 22);
            numbersDecimalsRadio.TabIndex = 1;
            numbersDecimalsRadio.Text = Ui.NumericNumbersDecimals;
            numbersDecimalsRadio.UseVisualStyleBackColor = true;
            numbersDecimalsRadio.CheckedChanged += numbersRadio_CheckedChanged;
            //
            // gridGroup
            //
            gridGroup.AccessibleName = Ui.SettingsGrid;
            gridGroup.Controls.Add(gridCheckBox);
            gridGroup.Location = new System.Drawing.Point(12, 396);
            gridGroup.Name = "gridGroup";
            gridGroup.Size = new System.Drawing.Size(336, 54);
            gridGroup.TabIndex = 4;
            gridGroup.TabStop = false;
            gridGroup.Text = Ui.SettingsGrid;
            //
            // gridCheckBox
            //
            gridCheckBox.AccessibleName = Ui.SettingsGridShow;
            gridCheckBox.AutoSize = true;
            gridCheckBox.Location = new System.Drawing.Point(12, 22);
            gridCheckBox.Name = "gridCheckBox";
            gridCheckBox.Size = new System.Drawing.Size(300, 22);
            gridCheckBox.TabIndex = 0;
            gridCheckBox.Text = Ui.SettingsGridShow;
            gridCheckBox.UseVisualStyleBackColor = true;
            gridCheckBox.CheckedChanged += gridCheckBox_CheckedChanged;
            //
            // animationsGroup
            //
            animationsGroup.AccessibleName = Ui.SettingsAnimations;
            animationsGroup.Controls.Add(animationsCheckBox);
            animationsGroup.Location = new System.Drawing.Point(12, 456);
            animationsGroup.Name = "animationsGroup";
            animationsGroup.Size = new System.Drawing.Size(336, 54);
            animationsGroup.TabIndex = 5;
            animationsGroup.TabStop = false;
            animationsGroup.Text = Ui.SettingsAnimations;
            //
            // animationsCheckBox
            //
            animationsCheckBox.AccessibleName = Ui.SettingsAnimationsOn;
            animationsCheckBox.AutoSize = true;
            animationsCheckBox.Location = new System.Drawing.Point(12, 22);
            animationsCheckBox.Name = "animationsCheckBox";
            animationsCheckBox.Size = new System.Drawing.Size(300, 22);
            animationsCheckBox.TabIndex = 0;
            animationsCheckBox.Text = Ui.SettingsAnimationsOn;
            animationsCheckBox.UseVisualStyleBackColor = true;
            animationsCheckBox.CheckedChanged += animationsCheckBox_CheckedChanged;
            //
            // startGroup
            //
            startGroup.AccessibleName = Ui.SettingsStart;
            startGroup.Controls.Add(alwaysSectionCheckBox);
            startGroup.Location = new System.Drawing.Point(12, 522);
            startGroup.Name = "startGroup";
            startGroup.Size = new System.Drawing.Size(336, 54);
            startGroup.TabIndex = 8;
            startGroup.TabStop = false;
            startGroup.Text = Ui.SettingsStart;
            //
            // alwaysSectionCheckBox
            //
            alwaysSectionCheckBox.AccessibleName = Ui.SettingsAlwaysSection;
            alwaysSectionCheckBox.AutoSize = true;
            alwaysSectionCheckBox.Location = new System.Drawing.Point(12, 22);
            alwaysSectionCheckBox.Name = "alwaysSectionCheckBox";
            alwaysSectionCheckBox.Size = new System.Drawing.Size(300, 22);
            alwaysSectionCheckBox.TabIndex = 0;
            alwaysSectionCheckBox.Text = Ui.SettingsAlwaysSection;
            alwaysSectionCheckBox.UseVisualStyleBackColor = true;
            alwaysSectionCheckBox.CheckedChanged += alwaysSectionCheckBox_CheckedChanged;
            //
            // resetButton
            //
            resetButton.AccessibleName = Ui.SettingsReset;
            resetButton.Location = new System.Drawing.Point(12, 590);
            resetButton.Name = "resetButton";
            resetButton.Size = new System.Drawing.Size(160, 32);
            resetButton.TabIndex = 6;
            resetButton.Text = Ui.SettingsReset;
            resetButton.UseVisualStyleBackColor = true;
            resetButton.Click += resetButton_Click;
            //
            // closeButton
            //
            closeButton.AccessibleName = Ui.SettingsClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Location = new System.Drawing.Point(248, 590);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(100, 32);
            closeButton.TabIndex = 7;
            closeButton.Text = Ui.SettingsClose;
            closeButton.UseVisualStyleBackColor = true;
            //
            // SettingsForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(360, 638);
            Controls.Add(closeButton);
            Controls.Add(animationsGroup);
            Controls.Add(startGroup);
            Controls.Add(resetButton);
            Controls.Add(gridGroup);
            Controls.Add(numbersGroup);
            Controls.Add(separatorGroup);
            Controls.Add(sumGroup);
            Controls.Add(themeGroup);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SettingsForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.SettingsHeading;
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Button resetButton;
        private System.Windows.Forms.Button closeButton;
        private System.Windows.Forms.GroupBox themeGroup;
        private System.Windows.Forms.GroupBox sumGroup;
        private System.Windows.Forms.GroupBox separatorGroup;
        private System.Windows.Forms.GroupBox numbersGroup;
        private System.Windows.Forms.RadioButton themeSystemRadio;
        private System.Windows.Forms.RadioButton themeLightRadio;
        private System.Windows.Forms.RadioButton themeDarkRadio;
        private System.Windows.Forms.RadioButton sumSignsRadio;
        private System.Windows.Forms.RadioButton sumFilledRadio;
        private System.Windows.Forms.RadioButton separatorCommaRadio;
        private System.Windows.Forms.RadioButton separatorDotRadio;
        private System.Windows.Forms.RadioButton numbersFractionsRadio;
        private System.Windows.Forms.RadioButton numbersDecimalsRadio;
        private System.Windows.Forms.CheckBox gridCheckBox;
        private System.Windows.Forms.GroupBox gridGroup;
        private System.Windows.Forms.GroupBox animationsGroup;
        private System.Windows.Forms.CheckBox animationsCheckBox;
        private System.Windows.Forms.GroupBox startGroup;
        private System.Windows.Forms.CheckBox alwaysSectionCheckBox;
    }
}
