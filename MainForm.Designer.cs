using System.Windows.Forms;

namespace DisplaySwitch
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private Button btnInternal;
        private Button btnExternal;
        private Button btnClone;
        private Button btnExtend;
        private TableLayoutPanel layout;
        private Label titleLabel;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            this.Text = "DisplaySwitch";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = true;
            this.ClientSize = new System.Drawing.Size(380, 180);

            titleLabel = new Label();
            titleLabel.Text = "Display Switch";
            titleLabel.Dock = DockStyle.Top;
            titleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            titleLabel.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            titleLabel.Height = 32;

            layout = new TableLayoutPanel();
            layout.RowCount = 2;
            layout.ColumnCount = 2;
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(12);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            btnInternal = new Button();
            btnInternal.Text = "内蔵 (Internal)";
            btnInternal.Dock = DockStyle.Fill;
            btnInternal.Click += btnInternal_Click;

            btnExternal = new Button();
            btnExternal.Text = "外部 (External)";
            btnExternal.Dock = DockStyle.Fill;
            btnExternal.Click += btnExternal_Click;

            btnClone = new Button();
            btnClone.Text = "複製 (Clone)";
            btnClone.Dock = DockStyle.Fill;
            btnClone.Click += btnClone_Click;

            btnExtend = new Button();
            btnExtend.Text = "拡張 (Extend)";
            btnExtend.Dock = DockStyle.Fill;
            btnExtend.Click += btnExtend_Click;

            layout.Controls.Add(btnInternal, 0, 0);
            layout.Controls.Add(btnExternal, 1, 0);
            layout.Controls.Add(btnClone, 0, 1);
            layout.Controls.Add(btnExtend, 1, 1);

            var panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(0, 32, 0, 0);
            panel.Controls.Add(layout);
            panel.Controls.Add(titleLabel);

            this.Controls.Add(panel);
        }

        #endregion
    }
}
