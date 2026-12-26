using YieldFlo.Language;

namespace YieldFlo.Forms
{
    partial class frmScaleWeights
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlTitle       = new System.Windows.Forms.Panel();
            this.lblTitle       = new System.Windows.Forms.Label();
            this.pnlContent     = new System.Windows.Forms.Panel();
            this.cboCombine     = new System.Windows.Forms.ComboBox();
            this.cboCrop        = new System.Windows.Forms.ComboBox();
            this.cboYear        = new System.Windows.Forms.ComboBox();
            this.btnUnit        = new System.Windows.Forms.Button();
            this.lvJobs         = new System.Windows.Forms.ListView();
            this.lblFactor      = new System.Windows.Forms.Label();
            this.btnApply       = new System.Windows.Forms.Button();
            this.btnScaleClose  = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // ── Title bar ────────────────────────────────────────────────────
            this.pnlTitle.Dock   = System.Windows.Forms.DockStyle.Top;
            this.pnlTitle.Height = 48;

            this.lblTitle.Text      = Lang.lgScaleWeights;
            this.lblTitle.Font      = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(180, 200, 220);
            this.lblTitle.AutoSize  = false;
            this.lblTitle.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.pnlTitle.Controls.Add(this.lblTitle);

            // ── Content ───────────────────────────────────────────────────────
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Fill;

            var inputFont = new System.Drawing.Font("Microsoft Sans Serif", 14.25F);
            var btnFont   = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);

            void Combo(System.Windows.Forms.ComboBox cbo, int x, int w, System.EventHandler changed)
            {
                cbo.Location      = new System.Drawing.Point(x, 6);
                cbo.Size          = new System.Drawing.Size(w, 32);
                cbo.Font          = inputFont;
                cbo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
                cbo.SelectedIndexChanged += changed;
            }
            Combo(this.cboCombine, 4,   300, this.cboCombine_SelectedIndexChanged);
            Combo(this.cboCrop,    312, 240, this.cboCrop_SelectedIndexChanged);
            Combo(this.cboYear,    560, 120, this.cboYear_SelectedIndexChanged);

            void Btn(System.Windows.Forms.Button btn, string text, int x, int y, int w, int h, System.EventHandler click)
            {
                btn.Text      = text;
                btn.Font      = btnFont;
                btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
                btn.Location  = new System.Drawing.Point(x, y);
                btn.Size      = new System.Drawing.Size(w, h);
                btn.Click    += click;
            }
            Btn(this.btnUnit,       "lbs",         872, 3,   100, 36, this.btnUnit_Click);
            Btn(this.btnApply,      Lang.lgApply,  604, 474, 180, 48, this.btnApply_Click);
            Btn(this.btnScaleClose, Lang.lgClose,  792, 474, 180, 48, this.btnScaleClose_Click);

            this.lvJobs.Location      = new System.Drawing.Point(4, 44);
            this.lvJobs.Size          = new System.Drawing.Size(968, 420);
            this.lvJobs.Font          = inputFont;
            this.lvJobs.View          = System.Windows.Forms.View.Details;
            this.lvJobs.CheckBoxes    = true;
            this.lvJobs.FullRowSelect = true;
            this.lvJobs.MultiSelect   = false;
            this.lvJobs.BorderStyle   = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lvJobs.HeaderStyle   = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            this.lvJobs.ItemChecked  += new System.Windows.Forms.ItemCheckedEventHandler(this.lvJobs_ItemChecked);
            this.lvJobs.MouseClick   += new System.Windows.Forms.MouseEventHandler(this.lvJobs_MouseClick);

            this.lblFactor.Location  = new System.Drawing.Point(8, 474);
            this.lblFactor.Size      = new System.Drawing.Size(588, 48);
            this.lblFactor.Font      = btnFont;
            this.lblFactor.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.pnlContent.Controls.AddRange(new System.Windows.Forms.Control[] {
                cboCombine, cboCrop, cboYear, btnUnit, lvJobs, lblFactor, btnApply, btnScaleClose });

            // ── Form ──────────────────────────────────────────────────────────
            this.ClientSize      = new System.Drawing.Size(980, 580);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Padding         = new System.Windows.Forms.Padding(2);
            this.BackColor       = System.Drawing.Color.White;
            this.TopMost         = true;
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font            = inputFont;
            this.Name            = "frmScaleWeights";
            this.Text            = Lang.lgScaleWeights;
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlTitle);
            this.Load += new System.EventHandler(this.frmScaleWeights_Load);

            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel    pnlTitle;
        private System.Windows.Forms.Label    lblTitle;
        private System.Windows.Forms.Panel    pnlContent;
        private System.Windows.Forms.ComboBox cboCombine;
        private System.Windows.Forms.ComboBox cboCrop;
        private System.Windows.Forms.ComboBox cboYear;
        private System.Windows.Forms.Button   btnUnit;
        private System.Windows.Forms.ListView lvJobs;
        private System.Windows.Forms.Label    lblFactor;
        private System.Windows.Forms.Button   btnApply;
        private System.Windows.Forms.Button   btnScaleClose;
    }
}
