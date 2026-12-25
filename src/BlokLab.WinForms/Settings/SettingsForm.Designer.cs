namespace BlokLab.WinForms.Settings
{
    partial class SettingsForm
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
            // Dalsze kontrolki okna.
            themeDarkRadio = new System.Windows.Forms.RadioButton();
            sumSignsRadio = new System.Windows.Forms.RadioButton();
            sumFilledRadio = new System.Windows.Forms.RadioButton();
            separatorCommaRadio = new System.Windows.Forms.RadioButton();
            separatorDotRadio = new System.Windows.Forms.RadioButton();
            numbersFractionsRadio = new System.Windows.Forms.RadioButton();
            numbersDecimalsRadio = new System.Windows.Forms.RadioButton();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // themeGroup: grupa „Motyw”
            //
            themeGroup.AccessibleName = Ui.ThemeLabel;
            // Kontrolki umieszczone w themeGroup.
            themeGroup.Controls.Add(themeSystemRadio);
            themeGroup.Controls.Add(themeLightRadio);
            themeGroup.Controls.Add(themeDarkRadio);
            // Dalsze ustawienia themeGroup: położenie, rozmiar, napisy.
            themeGroup.Location = new System.Drawing.Point(12, 12);
            themeGroup.Name = "themeGroup";
            themeGroup.Size = new System.Drawing.Size(336, 110);
            themeGroup.TabIndex = 0;
            themeGroup.TabStop = false;
            themeGroup.Text = Ui.ThemeLabel;
            //
            // sumGroup: grupa „Styl sumatora”
            //
            sumGroup.AccessibleName = Ui.SettingsSumStyle;
            // Kontrolki umieszczone w sumGroup.
            sumGroup.Controls.Add(sumSignsRadio);
            sumGroup.Controls.Add(sumFilledRadio);
            // Dalsze ustawienia sumGroup: położenie, rozmiar, napisy.
            sumGroup.Location = new System.Drawing.Point(12, 126);
            sumGroup.Name = "sumGroup";
            sumGroup.Size = new System.Drawing.Size(336, 86);
            sumGroup.TabIndex = 1;
            sumGroup.TabStop = false;
            sumGroup.Text = Ui.SettingsSumStyle;
            //
            // separatorGroup: grupa „Separator dziesiętny”
            //
            separatorGroup.AccessibleName = Ui.SettingsSeparator;
            // Kontrolki umieszczone w separatorGroup.
            separatorGroup.Controls.Add(separatorCommaRadio);
            separatorGroup.Controls.Add(separatorDotRadio);
            // Dalsze ustawienia separatorGroup: położenie, rozmiar, napisy.
            separatorGroup.Location = new System.Drawing.Point(360, 12);
            separatorGroup.Name = "separatorGroup";
            separatorGroup.Size = new System.Drawing.Size(336, 86);
            separatorGroup.TabIndex = 2;
            separatorGroup.TabStop = false;
            separatorGroup.Text = Ui.SettingsSeparator;
            //
            // numbersGroup: grupa „Liczby w rozwiązaniu”
            //
            numbersGroup.AccessibleName = Ui.SettingsNumbers;
            // Kontrolki umieszczone w numbersGroup.
            numbersGroup.Controls.Add(numbersFractionsRadio);
            numbersGroup.Controls.Add(numbersDecimalsRadio);
            // Dalsze ustawienia numbersGroup: położenie, rozmiar, napisy.
            numbersGroup.Location = new System.Drawing.Point(360, 102);
            numbersGroup.Name = "numbersGroup";
            numbersGroup.Size = new System.Drawing.Size(336, 86);
            numbersGroup.TabIndex = 3;
            numbersGroup.TabStop = false;
            numbersGroup.Text = Ui.SettingsNumbers;
            //
            // themeSystemRadio: przełącznik „systemowy”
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
            // themeLightRadio: przełącznik „jasny”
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
            // themeDarkRadio: przełącznik „ciemny”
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
            // sumSignsRadio: przełącznik „znaki ±”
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
            // sumFilledRadio: przełącznik „zaczernione pole”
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
            // separatorCommaRadio: przełącznik „przecinek (0,5)”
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
            // separatorDotRadio: przełącznik „kropka (0.5)”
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
            // numbersFractionsRadio: przełącznik „ułamki”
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
            // numbersDecimalsRadio: przełącznik „dziesiętne”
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
            // gridGroup: grupa „Siatka na płótnie”
            //
            gridGroup.AccessibleName = Ui.SettingsGrid;
            // Kontrolki umieszczone w gridGroup.
            gridGroup.Controls.Add(gridCheckBox);
            // Dalsze ustawienia gridGroup: położenie, rozmiar, napisy.
            gridGroup.Location = new System.Drawing.Point(12, 216);
            gridGroup.Name = "gridGroup";
            gridGroup.Size = new System.Drawing.Size(336, 54);
            gridGroup.TabIndex = 4;
            gridGroup.TabStop = false;
            gridGroup.Text = Ui.SettingsGrid;
            //
            // gridCheckBox: pole wyboru „pokaż siatkę”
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
            // animationsGroup: grupa „Animacje”
            //
            animationsGroup.AccessibleName = Ui.SettingsAnimations;
            // Kontrolki umieszczone w animationsGroup.
            animationsGroup.Controls.Add(animationsCheckBox);
            // Dalsze ustawienia animationsGroup: położenie, rozmiar, napisy.
            animationsGroup.Location = new System.Drawing.Point(12, 274);
            animationsGroup.Name = "animationsGroup";
            animationsGroup.Size = new System.Drawing.Size(336, 54);
            animationsGroup.TabIndex = 5;
            animationsGroup.TabStop = false;
            animationsGroup.Text = Ui.SettingsAnimations;
            //
            // animationsCheckBox: pole wyboru „animuj przejścia”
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
            // startGroup: grupa „Start programu”
            //
            startGroup.AccessibleName = Ui.SettingsStart;
            // Kontrolki umieszczone w startGroup.
            startGroup.Controls.Add(alwaysSectionCheckBox);
            // Dalsze ustawienia startGroup: położenie, rozmiar, napisy.
            startGroup.Location = new System.Drawing.Point(360, 192);
            startGroup.Name = "startGroup";
            startGroup.Size = new System.Drawing.Size(336, 54);
            startGroup.TabIndex = 8;
            startGroup.TabStop = false;
            startGroup.Text = Ui.SettingsStart;
            //
            // alwaysSectionCheckBox: pole wyboru „Zawsze otwieraj ten dział, bez ekranu wyboru”
            //
            alwaysSectionCheckBox.AccessibleName = Ui.SettingsAlwaysSection;
            alwaysSectionCheckBox.Location = new System.Drawing.Point(12, 22);
            alwaysSectionCheckBox.Name = "alwaysSectionCheckBox";
            alwaysSectionCheckBox.Size = new System.Drawing.Size(312, 22);
            alwaysSectionCheckBox.TabIndex = 0;
            alwaysSectionCheckBox.Text = Ui.SettingsAlwaysSection;
            alwaysSectionCheckBox.UseVisualStyleBackColor = true;
            alwaysSectionCheckBox.CheckedChanged += alwaysSectionCheckBox_CheckedChanged;
            //
            // resetButton: przycisk „Przywróć domyślne”
            //
            resetButton.AccessibleName = Ui.SettingsReset;
            resetButton.Location = new System.Drawing.Point(12, 344);
            resetButton.Name = "resetButton";
            resetButton.Size = new System.Drawing.Size(160, 32);
            resetButton.TabIndex = 6;
            resetButton.Text = Ui.SettingsReset;
            resetButton.UseVisualStyleBackColor = true;
            resetButton.Click += resetButton_Click;
            //
            // closeButton: przycisk „Zamknij”
            //
            closeButton.AccessibleName = Ui.SettingsClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            closeButton.Location = new System.Drawing.Point(596, 344);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(100, 32);
            closeButton.TabIndex = 7;
            closeButton.Text = Ui.SettingsClose;
            closeButton.UseVisualStyleBackColor = true;
            //
            // SettingsForm: całe okno, tytuł „Ustawienia”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(708, 388);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(closeButton);
            Controls.Add(animationsGroup);
            Controls.Add(startGroup);
            Controls.Add(resetButton);
            Controls.Add(gridGroup);
            Controls.Add(numbersGroup);
            Controls.Add(separatorGroup);
            Controls.Add(sumGroup);
            Controls.Add(themeGroup);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SettingsForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.SettingsHeading;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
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
        // Dalsze pola kontrolek.
        private System.Windows.Forms.RadioButton numbersDecimalsRadio;
        private System.Windows.Forms.CheckBox gridCheckBox;
        private System.Windows.Forms.GroupBox gridGroup;
        private System.Windows.Forms.GroupBox animationsGroup;
        private System.Windows.Forms.CheckBox animationsCheckBox;
        private System.Windows.Forms.GroupBox startGroup;
        private System.Windows.Forms.CheckBox alwaysSectionCheckBox;
    }
}
