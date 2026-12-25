namespace BlokLab.WinForms.Help
{
    partial class AboutForm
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
            markPanel = new System.Windows.Forms.Panel();
            nameLabel = new System.Windows.Forms.Label();
            versionLabel = new System.Windows.Forms.Label();
            leadLabel = new System.Windows.Forms.Label();
            authorCaption = new System.Windows.Forms.Label();
            authorValue = new System.Windows.Forms.Label();
            schoolCaption = new System.Windows.Forms.Label();
            schoolValue = new System.Windows.Forms.Label();
            facultyCaption = new System.Windows.Forms.Label();
            facultyValue = new System.Windows.Forms.Label();
            fieldCaption = new System.Windows.Forms.Label();
            fieldValue = new System.Windows.Forms.Label();
            courseCaption = new System.Windows.Forms.Label();
            courseValue = new System.Windows.Forms.Label();
            // Dalsze kontrolki okna.
            teacherCaption = new System.Windows.Forms.Label();
            teacherValue = new System.Windows.Forms.Label();
            yearCaption = new System.Windows.Forms.Label();
            yearValue = new System.Windows.Forms.Label();
            repositoryCaption = new System.Windows.Forms.Label();
            repositoryLink = new System.Windows.Forms.LinkLabel();
            technologyLabel = new System.Windows.Forms.Label();
            closeButton = new System.Windows.Forms.Button();
            // Wstrzymujemy układ kontrolek na czas ustawiania (szybciej i bez migotania).
            SuspendLayout();
            //
            // markPanel: panel, na którym rysuje się znak programu
            //
            markPanel.Location = new System.Drawing.Point(24, 24);
            markPanel.Name = "markPanel";
            markPanel.Size = new System.Drawing.Size(56, 56);
            markPanel.TabIndex = 0;
            markPanel.Paint += markPanel_Paint;
            //
            // nameLabel: etykieta „BlokLab”
            //
            nameLabel.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            nameLabel.Location = new System.Drawing.Point(94, 22);
            nameLabel.Name = "nameLabel";
            nameLabel.Size = new System.Drawing.Size(402, 32);
            nameLabel.TabIndex = 1;
            nameLabel.Text = Ui.AppName;
            //
            // versionLabel: etykieta z numerem wersji
            //
            versionLabel.Location = new System.Drawing.Point(97, 56);
            versionLabel.Name = "versionLabel";
            versionLabel.Size = new System.Drawing.Size(399, 22);
            versionLabel.TabIndex = 2;
            //
            // leadLabel: etykieta „BlokLab pomaga rozwiązywać schematy blokowe z automatyki dokładnie i…”
            //
            leadLabel.Location = new System.Drawing.Point(24, 96);
            leadLabel.Name = "leadLabel";
            leadLabel.Size = new System.Drawing.Size(472, 40);
            leadLabel.TabIndex = 3;
            leadLabel.Text = Ui.AboutLead;
            //
            // authorCaption: etykieta „Autor”
            //
            authorCaption.Location = new System.Drawing.Point(24, 148);
            authorCaption.Name = "authorCaption";
            authorCaption.Size = new System.Drawing.Size(130, 22);
            authorCaption.TabIndex = 4;
            authorCaption.Text = Ui.AboutAuthorLabel;
            //
            // authorValue: etykieta „Łukasz Wilk”
            //
            authorValue.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            authorValue.Location = new System.Drawing.Point(160, 148);
            authorValue.Name = "authorValue";
            authorValue.Size = new System.Drawing.Size(336, 22);
            authorValue.TabIndex = 5;
            authorValue.Text = Ui.AboutAuthor;
            //
            // schoolCaption: etykieta „Uczelnia”
            //
            schoolCaption.Location = new System.Drawing.Point(24, 174);
            schoolCaption.Name = "schoolCaption";
            schoolCaption.Size = new System.Drawing.Size(130, 22);
            schoolCaption.TabIndex = 6;
            schoolCaption.Text = Ui.AboutSchoolLabel;
            //
            // schoolValue: etykieta „AGH w Krakowie”
            //
            schoolValue.Location = new System.Drawing.Point(160, 174);
            schoolValue.Name = "schoolValue";
            schoolValue.Size = new System.Drawing.Size(336, 22);
            schoolValue.TabIndex = 7;
            schoolValue.Text = Ui.AboutSchool;
            //
            // facultyCaption: etykieta „Wydział”
            //
            facultyCaption.Location = new System.Drawing.Point(24, 200);
            facultyCaption.Name = "facultyCaption";
            facultyCaption.Size = new System.Drawing.Size(130, 22);
            facultyCaption.TabIndex = 8;
            facultyCaption.Text = Ui.AboutFacultyLabel;
            //
            // facultyValue: etykieta „Inżynierii Mechanicznej i Robotyki”
            //
            facultyValue.Location = new System.Drawing.Point(160, 200);
            facultyValue.Name = "facultyValue";
            facultyValue.Size = new System.Drawing.Size(336, 22);
            facultyValue.TabIndex = 9;
            facultyValue.Text = Ui.AboutFaculty;
            //
            // fieldCaption: etykieta „Kierunek”
            //
            fieldCaption.Location = new System.Drawing.Point(24, 226);
            fieldCaption.Name = "fieldCaption";
            fieldCaption.Size = new System.Drawing.Size(130, 22);
            fieldCaption.TabIndex = 10;
            fieldCaption.Text = Ui.AboutFieldLabel;
            //
            // fieldValue: etykieta „Automatyka Przemysłowa i Robotyka”
            //
            fieldValue.Location = new System.Drawing.Point(160, 226);
            fieldValue.Name = "fieldValue";
            fieldValue.Size = new System.Drawing.Size(336, 22);
            fieldValue.TabIndex = 11;
            fieldValue.Text = Ui.AboutField;
            //
            // courseCaption: etykieta „Przedmiot”
            //
            courseCaption.Location = new System.Drawing.Point(24, 252);
            courseCaption.Name = "courseCaption";
            courseCaption.Size = new System.Drawing.Size(130, 22);
            courseCaption.TabIndex = 12;
            courseCaption.Text = Ui.AboutCourseLabel;
            //
            // courseValue: etykieta „Programowanie obiektowe w C#”
            //
            courseValue.Location = new System.Drawing.Point(160, 252);
            courseValue.Name = "courseValue";
            courseValue.Size = new System.Drawing.Size(336, 22);
            courseValue.TabIndex = 13;
            courseValue.Text = Ui.AboutCourse;
            //
            // teacherCaption: etykieta „Prowadzący”
            //
            teacherCaption.Location = new System.Drawing.Point(24, 278);
            teacherCaption.Name = "teacherCaption";
            teacherCaption.Size = new System.Drawing.Size(130, 22);
            teacherCaption.TabIndex = 14;
            teacherCaption.Text = Ui.AboutTeacherLabel;
            //
            // teacherValue: etykieta „dr inż. Tymoteusz Turlej”
            //
            teacherValue.Location = new System.Drawing.Point(160, 278);
            teacherValue.Name = "teacherValue";
            teacherValue.Size = new System.Drawing.Size(336, 22);
            teacherValue.TabIndex = 15;
            teacherValue.Text = Ui.AboutTeacher;
            //
            // yearCaption: etykieta „Rok akademicki”
            //
            yearCaption.Location = new System.Drawing.Point(24, 304);
            yearCaption.Name = "yearCaption";
            yearCaption.Size = new System.Drawing.Size(130, 22);
            yearCaption.TabIndex = 16;
            yearCaption.Text = Ui.AboutYearLabel;
            //
            // yearValue: etykieta „2026/2027, semestr zimowy”
            //
            yearValue.Location = new System.Drawing.Point(160, 304);
            yearValue.Name = "yearValue";
            yearValue.Size = new System.Drawing.Size(336, 22);
            yearValue.TabIndex = 17;
            yearValue.Text = Ui.AboutYear;
            //
            // repositoryCaption: etykieta „Repozytorium”
            //
            repositoryCaption.Location = new System.Drawing.Point(24, 330);
            repositoryCaption.Name = "repositoryCaption";
            repositoryCaption.Size = new System.Drawing.Size(130, 22);
            repositoryCaption.TabIndex = 18;
            repositoryCaption.Text = Ui.AboutRepositoryLabel;
            //
            // repositoryLink: odnośnik „github.com/LuKsv/bloklab”
            //
            repositoryLink.AccessibleName = Ui.AboutRepositoryLabel;
            repositoryLink.Location = new System.Drawing.Point(160, 330);
            repositoryLink.Name = "repositoryLink";
            repositoryLink.Size = new System.Drawing.Size(336, 22);
            repositoryLink.TabIndex = 19;
            repositoryLink.TabStop = true;
            repositoryLink.Text = Ui.AboutRepository;
            repositoryLink.LinkClicked += repositoryLink_LinkClicked;
            //
            // technologyLabel: etykieta „Napisany w C# 14 na .NET 10 i Windows Forms, bez bibliotek spoza .NET.”
            //
            technologyLabel.Location = new System.Drawing.Point(24, 366);
            technologyLabel.Name = "technologyLabel";
            technologyLabel.Size = new System.Drawing.Size(472, 40);
            technologyLabel.TabIndex = 20;
            technologyLabel.Text = Ui.AboutTechnology;
            //
            // closeButton: przycisk „Zamknij”
            //
            closeButton.AccessibleName = Ui.AboutClose;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            closeButton.Location = new System.Drawing.Point(396, 418);
            closeButton.Name = "closeButton";
            closeButton.Size = new System.Drawing.Size(100, 32);
            closeButton.TabIndex = 21;
            closeButton.Text = Ui.AboutClose;
            closeButton.UseVisualStyleBackColor = true;
            //
            // AboutForm: całe okno, tytuł „O projekcie”
            //
            AcceptButton = closeButton;
            // Skalowanie okna według rozdzielczości ekranu.
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = closeButton;
            ClientSize = new System.Drawing.Size(520, 470);
            // Kontrolki umieszczone bezpośrednio w oknie.
            Controls.Add(closeButton);
            Controls.Add(technologyLabel);
            Controls.Add(repositoryLink);
            Controls.Add(repositoryCaption);
            Controls.Add(yearValue);
            Controls.Add(yearCaption);
            Controls.Add(teacherValue);
            Controls.Add(teacherCaption);
            Controls.Add(courseValue);
            Controls.Add(courseCaption);
            Controls.Add(fieldValue);
            Controls.Add(fieldCaption);
            // Dalsze kontrolki w tym samym miejscu.
            Controls.Add(facultyValue);
            Controls.Add(facultyCaption);
            Controls.Add(schoolValue);
            Controls.Add(schoolCaption);
            Controls.Add(authorValue);
            Controls.Add(authorCaption);
            Controls.Add(leadLabel);
            Controls.Add(versionLabel);
            Controls.Add(nameLabel);
            Controls.Add(markPanel);
            // Ramka, położenie i przyciski okna.
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "AboutForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = Ui.AboutWindowTitle;
            // Wznawiamy układ kontrolek: teraz okno się ułoży.
            ResumeLayout(false);
        }

        #endregion

        // Pola kontrolek okna (tworzy je InitializeComponent).
        private System.Windows.Forms.Panel markPanel;
        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.Label versionLabel;
        private System.Windows.Forms.Label leadLabel;
        private System.Windows.Forms.Label authorCaption;
        private System.Windows.Forms.Label authorValue;
        private System.Windows.Forms.Label schoolCaption;
        private System.Windows.Forms.Label schoolValue;
        private System.Windows.Forms.Label facultyCaption;
        private System.Windows.Forms.Label facultyValue;
        private System.Windows.Forms.Label fieldCaption;
        private System.Windows.Forms.Label fieldValue;
        private System.Windows.Forms.Label courseCaption;
        private System.Windows.Forms.Label courseValue;
        // Dalsze pola kontrolek.
        private System.Windows.Forms.Label teacherCaption;
        private System.Windows.Forms.Label teacherValue;
        private System.Windows.Forms.Label yearCaption;
        private System.Windows.Forms.Label yearValue;
        private System.Windows.Forms.Label repositoryCaption;
        private System.Windows.Forms.LinkLabel repositoryLink;
        private System.Windows.Forms.Label technologyLabel;
        private System.Windows.Forms.Button closeButton;
    }
}
