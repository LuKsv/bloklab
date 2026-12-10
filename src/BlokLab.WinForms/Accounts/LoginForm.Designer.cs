namespace BlokLab.WinForms.Accounts
{
    partial class LoginForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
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
        private void InitializeComponent()
        {
            tabControl = new System.Windows.Forms.TabControl();
            logInPage = new System.Windows.Forms.TabPage();
            logInErrorLabel = new System.Windows.Forms.Label();
            logInButton = new System.Windows.Forms.Button();
            logInPasswordTextBox = new System.Windows.Forms.TextBox();
            logInPasswordLabel = new System.Windows.Forms.Label();
            logInLoginTextBox = new System.Windows.Forms.TextBox();
            logInLoginLabel = new System.Windows.Forms.Label();
            createPage = new System.Windows.Forms.TabPage();
            createErrorLabel = new System.Windows.Forms.Label();
            createButton = new System.Windows.Forms.Button();
            createRepeatTextBox = new System.Windows.Forms.TextBox();
            createRepeatLabel = new System.Windows.Forms.Label();
            createPasswordTextBox = new System.Windows.Forms.TextBox();
            createPasswordLabel = new System.Windows.Forms.Label();
            createLoginTextBox = new System.Windows.Forms.TextBox();
            createLoginLabel = new System.Windows.Forms.Label();
            noteLabel = new System.Windows.Forms.Label();
            tabControl.SuspendLayout();
            logInPage.SuspendLayout();
            createPage.SuspendLayout();
            SuspendLayout();
            //
            // tabControl
            //
            tabControl.Controls.Add(logInPage);
            tabControl.Controls.Add(createPage);
            tabControl.Location = new System.Drawing.Point(16, 16);
            tabControl.Name = "tabControl";
            tabControl.SelectedIndex = 0;
            tabControl.Size = new System.Drawing.Size(388, 292);
            tabControl.TabIndex = 0;
            tabControl.SelectedIndexChanged += tabControl_SelectedIndexChanged;
            //
            // logInPage
            //
            logInPage.Controls.Add(logInErrorLabel);
            logInPage.Controls.Add(logInButton);
            logInPage.Controls.Add(logInPasswordTextBox);
            logInPage.Controls.Add(logInPasswordLabel);
            logInPage.Controls.Add(logInLoginTextBox);
            logInPage.Controls.Add(logInLoginLabel);
            logInPage.Location = new System.Drawing.Point(4, 24);
            logInPage.Name = "logInPage";
            logInPage.Padding = new System.Windows.Forms.Padding(12);
            logInPage.Size = new System.Drawing.Size(380, 264);
            logInPage.TabIndex = 0;
            logInPage.Text = Ui.AccountTabLogIn;
            logInPage.UseVisualStyleBackColor = true;
            //
            // logInLoginLabel
            //
            logInLoginLabel.AutoSize = true;
            logInLoginLabel.Location = new System.Drawing.Point(16, 16);
            logInLoginLabel.Name = "logInLoginLabel";
            logInLoginLabel.Size = new System.Drawing.Size(36, 15);
            logInLoginLabel.TabIndex = 0;
            logInLoginLabel.Text = Ui.AccountLoginLabel;
            //
            // logInLoginTextBox
            //
            logInLoginTextBox.Location = new System.Drawing.Point(16, 36);
            logInLoginTextBox.MaxLength = 32;
            logInLoginTextBox.Name = "logInLoginTextBox";
            logInLoginTextBox.Size = new System.Drawing.Size(344, 23);
            logInLoginTextBox.TabIndex = 1;
            //
            // logInPasswordLabel
            //
            logInPasswordLabel.AutoSize = true;
            logInPasswordLabel.Location = new System.Drawing.Point(16, 72);
            logInPasswordLabel.Name = "logInPasswordLabel";
            logInPasswordLabel.Size = new System.Drawing.Size(36, 15);
            logInPasswordLabel.TabIndex = 2;
            logInPasswordLabel.Text = Ui.AccountPasswordLabel;
            //
            // logInPasswordTextBox
            //
            logInPasswordTextBox.Location = new System.Drawing.Point(16, 92);
            logInPasswordTextBox.Name = "logInPasswordTextBox";
            logInPasswordTextBox.Size = new System.Drawing.Size(344, 23);
            logInPasswordTextBox.TabIndex = 3;
            logInPasswordTextBox.UseSystemPasswordChar = true;
            //
            // logInButton
            //
            logInButton.Location = new System.Drawing.Point(16, 176);
            logInButton.Name = "logInButton";
            logInButton.Size = new System.Drawing.Size(344, 32);
            logInButton.TabIndex = 4;
            logInButton.Text = Ui.AccountLogInButton;
            logInButton.UseVisualStyleBackColor = true;
            logInButton.Click += logInButton_Click;
            //
            // logInErrorLabel
            //
            logInErrorLabel.ForeColor = System.Drawing.Color.Firebrick;
            logInErrorLabel.Location = new System.Drawing.Point(16, 124);
            logInErrorLabel.Name = "logInErrorLabel";
            logInErrorLabel.Size = new System.Drawing.Size(344, 44);
            logInErrorLabel.TabIndex = 5;
            //
            // createPage
            //
            createPage.Controls.Add(createErrorLabel);
            createPage.Controls.Add(createButton);
            createPage.Controls.Add(createRepeatTextBox);
            createPage.Controls.Add(createRepeatLabel);
            createPage.Controls.Add(createPasswordTextBox);
            createPage.Controls.Add(createPasswordLabel);
            createPage.Controls.Add(createLoginTextBox);
            createPage.Controls.Add(createLoginLabel);
            createPage.Location = new System.Drawing.Point(4, 24);
            createPage.Name = "createPage";
            createPage.Padding = new System.Windows.Forms.Padding(12);
            createPage.Size = new System.Drawing.Size(380, 264);
            createPage.TabIndex = 1;
            createPage.Text = Ui.AccountTabCreate;
            createPage.UseVisualStyleBackColor = true;
            //
            // createLoginLabel
            //
            createLoginLabel.AutoSize = true;
            createLoginLabel.Location = new System.Drawing.Point(16, 12);
            createLoginLabel.Name = "createLoginLabel";
            createLoginLabel.Size = new System.Drawing.Size(36, 15);
            createLoginLabel.TabIndex = 0;
            createLoginLabel.Text = Ui.AccountLoginLabel;
            //
            // createLoginTextBox
            //
            createLoginTextBox.Location = new System.Drawing.Point(16, 32);
            createLoginTextBox.MaxLength = 32;
            createLoginTextBox.Name = "createLoginTextBox";
            createLoginTextBox.Size = new System.Drawing.Size(344, 23);
            createLoginTextBox.TabIndex = 1;
            //
            // createPasswordLabel
            //
            createPasswordLabel.AutoSize = true;
            createPasswordLabel.Location = new System.Drawing.Point(16, 64);
            createPasswordLabel.Name = "createPasswordLabel";
            createPasswordLabel.Size = new System.Drawing.Size(36, 15);
            createPasswordLabel.TabIndex = 2;
            createPasswordLabel.Text = Ui.AccountPasswordLabel;
            //
            // createPasswordTextBox
            //
            createPasswordTextBox.Location = new System.Drawing.Point(16, 84);
            createPasswordTextBox.Name = "createPasswordTextBox";
            createPasswordTextBox.Size = new System.Drawing.Size(344, 23);
            createPasswordTextBox.TabIndex = 3;
            createPasswordTextBox.UseSystemPasswordChar = true;
            //
            // createRepeatLabel
            //
            createRepeatLabel.AutoSize = true;
            createRepeatLabel.Location = new System.Drawing.Point(16, 116);
            createRepeatLabel.Name = "createRepeatLabel";
            createRepeatLabel.Size = new System.Drawing.Size(36, 15);
            createRepeatLabel.TabIndex = 4;
            createRepeatLabel.Text = Ui.AccountRepeatLabel;
            //
            // createRepeatTextBox
            //
            createRepeatTextBox.Location = new System.Drawing.Point(16, 136);
            createRepeatTextBox.Name = "createRepeatTextBox";
            createRepeatTextBox.Size = new System.Drawing.Size(344, 23);
            createRepeatTextBox.TabIndex = 5;
            createRepeatTextBox.UseSystemPasswordChar = true;
            //
            // createButton
            //
            createButton.Location = new System.Drawing.Point(16, 216);
            createButton.Name = "createButton";
            createButton.Size = new System.Drawing.Size(344, 32);
            createButton.TabIndex = 6;
            createButton.Text = Ui.AccountCreateButton;
            createButton.UseVisualStyleBackColor = true;
            createButton.Click += createButton_Click;
            //
            // createErrorLabel
            //
            createErrorLabel.ForeColor = System.Drawing.Color.Firebrick;
            createErrorLabel.Location = new System.Drawing.Point(16, 166);
            createErrorLabel.Name = "createErrorLabel";
            createErrorLabel.Size = new System.Drawing.Size(344, 44);
            createErrorLabel.TabIndex = 7;
            //
            // noteLabel
            //
            noteLabel.Location = new System.Drawing.Point(20, 316);
            noteLabel.Name = "noteLabel";
            noteLabel.Size = new System.Drawing.Size(380, 36);
            noteLabel.TabIndex = 1;
            noteLabel.Text = Ui.AccountLocalNote;
            //
            // LoginForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(420, 364);
            Controls.Add(noteLabel);
            Controls.Add(tabControl);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "LoginForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AccountLoginWindowTitle;
            tabControl.ResumeLayout(false);
            logInPage.ResumeLayout(false);
            logInPage.PerformLayout();
            createPage.ResumeLayout(false);
            createPage.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage logInPage;
        private System.Windows.Forms.TabPage createPage;
        private System.Windows.Forms.Label logInLoginLabel;
        private System.Windows.Forms.TextBox logInLoginTextBox;
        private System.Windows.Forms.Label logInPasswordLabel;
        private System.Windows.Forms.TextBox logInPasswordTextBox;
        private System.Windows.Forms.Button logInButton;
        private System.Windows.Forms.Label logInErrorLabel;
        private System.Windows.Forms.Label createLoginLabel;
        private System.Windows.Forms.TextBox createLoginTextBox;
        private System.Windows.Forms.Label createPasswordLabel;
        private System.Windows.Forms.TextBox createPasswordTextBox;
        private System.Windows.Forms.Label createRepeatLabel;
        private System.Windows.Forms.TextBox createRepeatTextBox;
        private System.Windows.Forms.Button createButton;
        private System.Windows.Forms.Label createErrorLabel;
        private System.Windows.Forms.Label noteLabel;
    }
}
