namespace BlokLab.WinForms.Accounts
{
    partial class LoginForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        // Pojemnik komponentów okna (np. podpowiedzi); zwalniany razem z oknem.
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        // Zwalnianie zasobów: najpierw komponenty okna, potem metoda bazowa.
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        // Tworzy kontrolki okna i ustawia ich właściwości (kod w kształcie projektanta Visual Studio).
        private void InitializeComponent()
        {
            // Tworzymy kontrolki okna.
            cardPanel = new BlokLab.WinForms.Controls.CardPanel();
            tabControl = new BlokLab.WinForms.Controls.ThemedTabControl();
            logInPage = new System.Windows.Forms.TabPage();
            logInErrorLabel = new System.Windows.Forms.Label();
            logInButton = new System.Windows.Forms.Button();
            rememberCheckBox = new System.Windows.Forms.CheckBox();
            logInShowCheckBox = new System.Windows.Forms.CheckBox();
            logInPasswordTextBox = new System.Windows.Forms.TextBox();
            logInPasswordLabel = new System.Windows.Forms.Label();
            logInLoginTextBox = new System.Windows.Forms.TextBox();
            logInLoginLabel = new System.Windows.Forms.Label();
            createPage = new System.Windows.Forms.TabPage();
            createErrorLabel = new System.Windows.Forms.Label();
            createButton = new System.Windows.Forms.Button();
            // Dalsze kontrolki okna.
            createShowCheckBox = new System.Windows.Forms.CheckBox();
            createRepeatTextBox = new System.Windows.Forms.TextBox();
            createRepeatLabel = new System.Windows.Forms.Label();
            strengthLabel = new System.Windows.Forms.Label();
            strengthBar = new BlokLab.WinForms.Controls.ThinProgressBar();
            createPasswordTextBox = new System.Windows.Forms.TextBox();
            createPasswordLabel = new System.Windows.Forms.Label();
            createLoginTextBox = new System.Windows.Forms.TextBox();
            createLoginLabel = new System.Windows.Forms.Label();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            cardPanel.SuspendLayout();
            tabControl.SuspendLayout();
            logInPage.SuspendLayout();
            createPage.SuspendLayout();
            SuspendLayout();
            //
            // cardPanel: karta z cieniem, w której są zakładki logowania
            //
            cardPanel.BackColor = System.Drawing.Color.Transparent;
            // Kontrolki umieszczone w cardPanel.
            cardPanel.Controls.Add(tabControl);
            // Dalsze ustawienia cardPanel: położenie, rozmiar, napisy.
            cardPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            cardPanel.Location = new System.Drawing.Point(0, 0);
            cardPanel.Name = "cardPanel";
            cardPanel.Padding = new System.Windows.Forms.Padding(8);
            cardPanel.Size = new System.Drawing.Size(440, 392);
            cardPanel.TabIndex = 0;
            //
            // tabControl: zakładki (rysowane w kolorach motywu) „Logowanie i zakładanie konta”
            //
            // Kontrolki umieszczone w tabControl.
            tabControl.Controls.Add(logInPage);
            tabControl.Controls.Add(createPage);
            // Dalsze ustawienia tabControl: położenie, rozmiar, napisy.
            tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            tabControl.Location = new System.Drawing.Point(18, 18);
            tabControl.Name = "tabControl";
            tabControl.AccessibleName = Ui.AccountTabsLabel;
            tabControl.SelectedIndex = 0;
            tabControl.Size = new System.Drawing.Size(404, 356);
            tabControl.TabIndex = 0;
            tabControl.SelectedIndexChanged += tabControl_SelectedIndexChanged;
            //
            // logInPage: strona zakładki „Zaloguj”
            //
            // Kontrolki umieszczone w logInPage.
            logInPage.Controls.Add(logInErrorLabel);
            logInPage.Controls.Add(logInButton);
            logInPage.Controls.Add(rememberCheckBox);
            logInPage.Controls.Add(logInShowCheckBox);
            logInPage.Controls.Add(logInPasswordTextBox);
            logInPage.Controls.Add(logInPasswordLabel);
            logInPage.Controls.Add(logInLoginTextBox);
            logInPage.Controls.Add(logInLoginLabel);
            // Dalsze ustawienia logInPage: położenie, rozmiar, napisy.
            logInPage.Location = new System.Drawing.Point(4, 24);
            logInPage.Name = "logInPage";
            logInPage.Padding = new System.Windows.Forms.Padding(12);
            logInPage.Size = new System.Drawing.Size(396, 328);
            logInPage.TabIndex = 0;
            logInPage.Text = Ui.AccountTabLogIn;
            logInPage.UseVisualStyleBackColor = true;
            //
            // logInLoginLabel: etykieta „Login”
            //
            logInLoginLabel.AutoSize = true;
            logInLoginLabel.Location = new System.Drawing.Point(20, 20);
            logInLoginLabel.Name = "logInLoginLabel";
            logInLoginLabel.Size = new System.Drawing.Size(36, 15);
            logInLoginLabel.TabIndex = 0;
            logInLoginLabel.Text = Ui.AccountLoginLabel;
            //
            // logInLoginTextBox: pole tekstowe „Login”
            //
            logInLoginTextBox.Location = new System.Drawing.Point(20, 40);
            logInLoginTextBox.MaxLength = 32;
            logInLoginTextBox.Name = "logInLoginTextBox";
            logInLoginTextBox.AccessibleName = Ui.AccountLoginLabel;
            logInLoginTextBox.Size = new System.Drawing.Size(356, 23);
            logInLoginTextBox.TabIndex = 1;
            //
            // logInPasswordLabel: etykieta „Hasło”
            //
            logInPasswordLabel.AutoSize = true;
            logInPasswordLabel.Location = new System.Drawing.Point(20, 80);
            logInPasswordLabel.Name = "logInPasswordLabel";
            logInPasswordLabel.Size = new System.Drawing.Size(36, 15);
            logInPasswordLabel.TabIndex = 2;
            logInPasswordLabel.Text = Ui.AccountPasswordLabel;
            //
            // logInPasswordTextBox: pole tekstowe „Hasło”
            //
            logInPasswordTextBox.Location = new System.Drawing.Point(20, 100);
            logInPasswordTextBox.Name = "logInPasswordTextBox";
            logInPasswordTextBox.AccessibleName = Ui.AccountPasswordLabel;
            logInPasswordTextBox.Size = new System.Drawing.Size(356, 23);
            logInPasswordTextBox.TabIndex = 3;
            logInPasswordTextBox.UseSystemPasswordChar = true;
            //
            // logInShowCheckBox: pole wyboru „Pokaż hasło”
            //
            logInShowCheckBox.AutoSize = true;
            logInShowCheckBox.Location = new System.Drawing.Point(20, 134);
            logInShowCheckBox.Name = "logInShowCheckBox";
            logInShowCheckBox.Size = new System.Drawing.Size(100, 19);
            logInShowCheckBox.TabIndex = 4;
            logInShowCheckBox.Text = Ui.AccountShowPassword;
            logInShowCheckBox.CheckedChanged += showCheckBox_CheckedChanged;
            //
            // rememberCheckBox: pole wyboru „Zapamiętaj login”
            //
            rememberCheckBox.AutoSize = true;
            rememberCheckBox.Checked = true;
            rememberCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
            rememberCheckBox.Location = new System.Drawing.Point(200, 134);
            rememberCheckBox.Name = "rememberCheckBox";
            rememberCheckBox.Size = new System.Drawing.Size(120, 19);
            rememberCheckBox.TabIndex = 5;
            rememberCheckBox.Text = Ui.AccountRememberLogin;
            //
            // logInErrorLabel: etykieta na komunikat błędu logowania
            //
            logInErrorLabel.ForeColor = System.Drawing.Color.Firebrick;
            logInErrorLabel.Location = new System.Drawing.Point(20, 168);
            logInErrorLabel.Name = "logInErrorLabel";
            logInErrorLabel.Size = new System.Drawing.Size(356, 48);
            logInErrorLabel.TabIndex = 6;
            //
            // logInButton: przycisk „Zaloguj się”
            //
            logInButton.Location = new System.Drawing.Point(20, 228);
            logInButton.Name = "logInButton";
            logInButton.Size = new System.Drawing.Size(356, 40);
            logInButton.TabIndex = 7;
            logInButton.Text = Ui.AccountLogInButton;
            logInButton.UseVisualStyleBackColor = true;
            logInButton.Click += logInButton_Click;
            //
            // createPage: strona zakładki „Załóż konto”
            //
            // Kontrolki umieszczone w createPage.
            createPage.Controls.Add(createErrorLabel);
            createPage.Controls.Add(createButton);
            createPage.Controls.Add(createShowCheckBox);
            createPage.Controls.Add(createRepeatTextBox);
            createPage.Controls.Add(createRepeatLabel);
            createPage.Controls.Add(strengthLabel);
            createPage.Controls.Add(strengthBar);
            createPage.Controls.Add(createPasswordTextBox);
            createPage.Controls.Add(createPasswordLabel);
            createPage.Controls.Add(createLoginTextBox);
            createPage.Controls.Add(createLoginLabel);
            // Dalsze ustawienia createPage: położenie, rozmiar, napisy.
            createPage.Location = new System.Drawing.Point(4, 24);
            createPage.Name = "createPage";
            createPage.Padding = new System.Windows.Forms.Padding(12);
            createPage.Size = new System.Drawing.Size(396, 328);
            createPage.TabIndex = 1;
            createPage.Text = Ui.AccountTabCreate;
            createPage.UseVisualStyleBackColor = true;
            //
            // createLoginLabel: etykieta „Login”
            //
            createLoginLabel.AutoSize = true;
            createLoginLabel.Location = new System.Drawing.Point(20, 16);
            createLoginLabel.Name = "createLoginLabel";
            createLoginLabel.Size = new System.Drawing.Size(36, 15);
            createLoginLabel.TabIndex = 0;
            createLoginLabel.Text = Ui.AccountLoginLabel;
            //
            // createLoginTextBox: pole tekstowe „Login”
            //
            createLoginTextBox.Location = new System.Drawing.Point(20, 36);
            createLoginTextBox.MaxLength = 32;
            createLoginTextBox.Name = "createLoginTextBox";
            createLoginTextBox.AccessibleName = Ui.AccountLoginLabel;
            createLoginTextBox.Size = new System.Drawing.Size(356, 23);
            createLoginTextBox.TabIndex = 1;
            //
            // createPasswordLabel: etykieta „Hasło”
            //
            createPasswordLabel.AutoSize = true;
            createPasswordLabel.Location = new System.Drawing.Point(20, 68);
            createPasswordLabel.Name = "createPasswordLabel";
            createPasswordLabel.Size = new System.Drawing.Size(36, 15);
            createPasswordLabel.TabIndex = 2;
            createPasswordLabel.Text = Ui.AccountPasswordLabel;
            //
            // createPasswordTextBox: pole tekstowe „Hasło”
            //
            createPasswordTextBox.Location = new System.Drawing.Point(20, 88);
            createPasswordTextBox.Name = "createPasswordTextBox";
            createPasswordTextBox.AccessibleName = Ui.AccountPasswordLabel;
            createPasswordTextBox.Size = new System.Drawing.Size(356, 23);
            createPasswordTextBox.TabIndex = 3;
            createPasswordTextBox.UseSystemPasswordChar = true;
            createPasswordTextBox.TextChanged += createPasswordTextBox_TextChanged;
            //
            // strengthBar: cienki pasek siły hasła
            //
            strengthBar.AccessibleName = Ui.AccountPasswordLabel;
            strengthBar.Location = new System.Drawing.Point(20, 118);
            strengthBar.Name = "strengthBar";
            strengthBar.Size = new System.Drawing.Size(356, 6);
            strengthBar.TabIndex = 4;
            //
            // strengthLabel: etykieta z oceną siły hasła
            //
            strengthLabel.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            strengthLabel.Location = new System.Drawing.Point(20, 126);
            strengthLabel.Name = "strengthLabel";
            strengthLabel.Size = new System.Drawing.Size(356, 18);
            strengthLabel.TabIndex = 5;
            //
            // createRepeatLabel: etykieta „Powtórz hasło”
            //
            createRepeatLabel.AutoSize = true;
            createRepeatLabel.Location = new System.Drawing.Point(20, 152);
            createRepeatLabel.Name = "createRepeatLabel";
            createRepeatLabel.Size = new System.Drawing.Size(36, 15);
            createRepeatLabel.TabIndex = 6;
            createRepeatLabel.Text = Ui.AccountRepeatLabel;
            //
            // createRepeatTextBox: pole tekstowe „Powtórz hasło”
            //
            createRepeatTextBox.Location = new System.Drawing.Point(20, 172);
            createRepeatTextBox.Name = "createRepeatTextBox";
            createRepeatTextBox.AccessibleName = Ui.AccountRepeatLabel;
            createRepeatTextBox.Size = new System.Drawing.Size(356, 23);
            createRepeatTextBox.TabIndex = 7;
            createRepeatTextBox.UseSystemPasswordChar = true;
            //
            // createShowCheckBox: pole wyboru „Pokaż hasło”
            //
            createShowCheckBox.AutoSize = true;
            createShowCheckBox.Location = new System.Drawing.Point(20, 204);
            createShowCheckBox.Name = "createShowCheckBox";
            createShowCheckBox.Size = new System.Drawing.Size(100, 19);
            createShowCheckBox.TabIndex = 8;
            createShowCheckBox.Text = Ui.AccountShowPassword;
            createShowCheckBox.CheckedChanged += showCheckBox_CheckedChanged;
            //
            // createErrorLabel: etykieta na komunikat błędu zakładania konta
            //
            createErrorLabel.ForeColor = System.Drawing.Color.Firebrick;
            createErrorLabel.Location = new System.Drawing.Point(20, 232);
            createErrorLabel.Name = "createErrorLabel";
            createErrorLabel.Size = new System.Drawing.Size(356, 40);
            createErrorLabel.TabIndex = 9;
            //
            // createButton: przycisk „Załóż konto i zaloguj”
            //
            createButton.Location = new System.Drawing.Point(20, 276);
            createButton.Name = "createButton";
            createButton.Size = new System.Drawing.Size(356, 40);
            createButton.TabIndex = 10;
            createButton.Text = Ui.AccountCreateButton;
            createButton.UseVisualStyleBackColor = true;
            createButton.Click += createButton_Click;
            //
            // LoginForm: całe okno, tytuł „BlokLab: logowanie”
            //
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(440, 392);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(cardPanel);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "LoginForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AccountLoginWindowTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            cardPanel.ResumeLayout(false);
            tabControl.ResumeLayout(false);
            logInPage.ResumeLayout(false);
            logInPage.PerformLayout();
            createPage.ResumeLayout(false);
            createPage.PerformLayout();
            // Na końcu układ całego okna.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private BlokLab.WinForms.Controls.CardPanel cardPanel;
        private BlokLab.WinForms.Controls.ThemedTabControl tabControl;
        private System.Windows.Forms.TabPage logInPage;
        private System.Windows.Forms.TabPage createPage;
        private System.Windows.Forms.Label logInLoginLabel;
        private System.Windows.Forms.TextBox logInLoginTextBox;
        private System.Windows.Forms.Label logInPasswordLabel;
        private System.Windows.Forms.TextBox logInPasswordTextBox;
        private System.Windows.Forms.CheckBox logInShowCheckBox;
        private System.Windows.Forms.CheckBox rememberCheckBox;
        private System.Windows.Forms.Button logInButton;
        private System.Windows.Forms.Label logInErrorLabel;
        private System.Windows.Forms.Label createLoginLabel;
        private System.Windows.Forms.TextBox createLoginTextBox;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Label createPasswordLabel;
        private System.Windows.Forms.TextBox createPasswordTextBox;
        private BlokLab.WinForms.Controls.ThinProgressBar strengthBar;
        private System.Windows.Forms.Label strengthLabel;
        private System.Windows.Forms.Label createRepeatLabel;
        private System.Windows.Forms.TextBox createRepeatTextBox;
        private System.Windows.Forms.CheckBox createShowCheckBox;
        private System.Windows.Forms.Button createButton;
        private System.Windows.Forms.Label createErrorLabel;
    }
}
