namespace BlokLab.WinForms
{
    partial class SectionShell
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
            menuStrip = new System.Windows.Forms.MenuStrip();
            toolStrip = new System.Windows.Forms.ToolStrip();
            statusStrip = new System.Windows.Forms.StatusStrip();
            body = new BlokLab.WinForms.Controls.FlatSplitContainer();
            palettePanel = new System.Windows.Forms.FlowLayoutPanel();
            workspace = new BlokLab.WinForms.Controls.FlatSplitContainer();
            canvasArea = new System.Windows.Forms.Panel();
            menuStrip.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)body).BeginInit();
            body.Panel1.SuspendLayout();
            body.Panel2.SuspendLayout();
            body.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)workspace).BeginInit();
            workspace.Panel1.SuspendLayout();
            workspace.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip
            //
            menuStrip.AccessibleName = Ui.MenuBarLabel;
            menuStrip.Location = new System.Drawing.Point(0, 0);
            menuStrip.Name = "menuStrip";
            menuStrip.Size = new System.Drawing.Size(1024, 24);
            menuStrip.TabIndex = 0;
            //
            // toolStrip
            //
            toolStrip.AccessibleName = Ui.ToolbarLabel;
            toolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            toolStrip.Location = new System.Drawing.Point(0, 24);
            toolStrip.Name = "toolStrip";
            toolStrip.Size = new System.Drawing.Size(1024, 25);
            toolStrip.TabIndex = 1;
            //
            // statusStrip
            //
            statusStrip.AccessibleName = Ui.StatusBarLabel;
            statusStrip.Location = new System.Drawing.Point(0, 678);
            statusStrip.Name = "statusStrip";
            statusStrip.SizingGrip = false;
            statusStrip.Size = new System.Drawing.Size(1024, 22);
            statusStrip.TabIndex = 2;
            //
            // body
            //
            body.AccessibleName = Ui.WindowLayoutLabel;
            body.Dock = System.Windows.Forms.DockStyle.Fill;
            body.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            body.Location = new System.Drawing.Point(0, 49);
            body.Name = "body";
            body.Panel1Shade = BlokLab.WinForms.Controls.PanelShade.Surface;
            body.Panel2Shade = BlokLab.WinForms.Controls.PanelShade.Bg;
            //
            // body.Panel1
            //
            body.Panel1.AccessibleName = Ui.EditorPaletteLabel;
            body.Panel1.Controls.Add(palettePanel);
            //
            // body.Panel2
            //
            body.Panel2.AccessibleName = Ui.WindowLayoutLabel;
            body.Panel2.Controls.Add(workspace);
            body.Size = new System.Drawing.Size(1024, 629);
            body.SplitterDistance = 104;
            body.TabIndex = 3;
            //
            // palettePanel
            //
            palettePanel.AccessibleName = Ui.EditorPaletteLabel;
            palettePanel.AccessibleRole = System.Windows.Forms.AccessibleRole.ToolBar;
            palettePanel.AutoScroll = true;
            palettePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            palettePanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            palettePanel.Location = new System.Drawing.Point(0, 0);
            palettePanel.Name = "palettePanel";
            palettePanel.Size = new System.Drawing.Size(104, 629);
            palettePanel.TabIndex = 0;
            palettePanel.WrapContents = false;
            //
            // workspace
            //
            workspace.AccessibleName = Ui.WindowLayoutLabel;
            workspace.Dock = System.Windows.Forms.DockStyle.Fill;
            workspace.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            workspace.Location = new System.Drawing.Point(0, 0);
            workspace.Name = "workspace";
            workspace.Panel1Shade = BlokLab.WinForms.Controls.PanelShade.Surface;
            workspace.Panel2Shade = BlokLab.WinForms.Controls.PanelShade.Surface;
            //
            // workspace.Panel1
            //
            workspace.Panel1.AccessibleName = Ui.EditorCanvasLabel;
            workspace.Panel1.Controls.Add(canvasArea);
            //
            // workspace.Panel2
            //
            workspace.Panel2.AccessibleName = Ui.EditorSolutionLabel;
            workspace.Size = new System.Drawing.Size(916, 629);
            workspace.SplitterDistance = 552;
            workspace.TabIndex = 0;
            //
            // canvasArea
            //
            canvasArea.AccessibleName = Ui.EditorCanvasLabel;
            canvasArea.AccessibleRole = System.Windows.Forms.AccessibleRole.Pane;
            canvasArea.Dock = System.Windows.Forms.DockStyle.Fill;
            canvasArea.Location = new System.Drawing.Point(0, 0);
            canvasArea.Name = "canvasArea";
            canvasArea.Size = new System.Drawing.Size(552, 629);
            canvasArea.TabIndex = 0;
            //
            // SectionShell
            //
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(1024, 700);
            Controls.Add(body);
            Controls.Add(statusStrip);
            Controls.Add(toolStrip);
            Controls.Add(menuStrip);
            MainMenuStrip = menuStrip;
            MinimumSize = new System.Drawing.Size(640, 480);
            Name = "SectionShell";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = Ui.AppName;
            menuStrip.ResumeLayout(false);
            menuStrip.PerformLayout();
            toolStrip.ResumeLayout(false);
            toolStrip.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            body.Panel1.ResumeLayout(false);
            body.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)body).EndInit();
            body.ResumeLayout(false);
            workspace.Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)workspace).EndInit();
            workspace.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        protected System.Windows.Forms.MenuStrip menuStrip;
        protected System.Windows.Forms.ToolStrip toolStrip;
        protected System.Windows.Forms.StatusStrip statusStrip;
        protected BlokLab.WinForms.Controls.FlatSplitContainer body;
        protected System.Windows.Forms.FlowLayoutPanel palettePanel;
        protected BlokLab.WinForms.Controls.FlatSplitContainer workspace;
        protected System.Windows.Forms.Panel canvasArea;
    }
}
