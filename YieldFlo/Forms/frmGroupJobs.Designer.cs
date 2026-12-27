using YieldFlo.Language;

namespace YieldFlo.Forms
{
    partial class frmGroupJobs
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
            this.cboCrop       = new System.Windows.Forms.ComboBox();
            this.cboYear       = new System.Windows.Forms.ComboBox();
            this.lvGroups      = new System.Windows.Forms.ListView();
            this.lvJobs        = new System.Windows.Forms.ListView();
            this.lblTicked     = new System.Windows.Forms.Label();
            this.lblName       = new System.Windows.Forms.Label();
            this.txtName       = new System.Windows.Forms.TextBox();
            this.btnUngroup    = new System.Windows.Forms.Button();
            this.btnGroup      = new System.Windows.Forms.Button();
            this.btnGroupClose = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // ── Title bar ────────────────────────────────────────────────────
            this.pnlTitle.Dock   = System.Windows.Forms.DockStyle.Top;
            this.pnlTitle.Height = 48;

            this.lblTitle.Text      = Lang.lgGroupJobs;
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
            Combo(this.cboCrop,    4,   240, this.cboCrop_SelectedIndexChanged);
            Combo(this.cboYear,    252, 120, this.cboYear_SelectedIndexChanged);

            void Btn(System.Windows.Forms.Button btn, string text, int x, int y, int w, int h, System.EventHandler click)
            {
                btn.Text      = text;
                btn.Font      = btnFont;
                btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
                btn.Location  = new System.Drawing.Point(x, y);
                btn.Size      = new System.Drawing.Size(w, h);
                btn.Click    += click;
            }
            Btn(this.btnUngroup,    Lang.lgUngroup, 4,   474, 180, 48, this.btnUngroup_Click);
            Btn(this.btnGroup,      Lang.lgGroup,   604, 474, 180, 48, this.btnGroup_Click);
            Btn(this.btnGroupClose, Lang.lgClose,   792, 474, 180, 48, this.btnGroupClose_Click);

            void Lst(System.Windows.Forms.ListView lv, int x, int w)
            {
                lv.Location      = new System.Drawing.Point(x, 44);
                lv.Size          = new System.Drawing.Size(w, 380);
                lv.Font          = inputFont;
                lv.View          = System.Windows.Forms.View.Details;
                lv.FullRowSelect = true;
                lv.MultiSelect   = false;
                lv.HideSelection = false;
                lv.BorderStyle   = System.Windows.Forms.BorderStyle.FixedSingle;
                lv.HeaderStyle   = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            }
            Lst(this.lvGroups, 4, 364);
            Lst(this.lvJobs, 372, 600);
            this.lvGroups.SelectedIndexChanged += new System.EventHandler(this.lvGroups_SelectedIndexChanged);
            this.lvJobs.CheckBoxes   = true;
            this.lvJobs.ItemCheck   += new System.Windows.Forms.ItemCheckEventHandler(this.lvJobs_ItemCheck);
            this.lvJobs.ItemChecked += new System.Windows.Forms.ItemCheckedEventHandler(this.lvJobs_ItemChecked);
            this.lvJobs.MouseClick  += new System.Windows.Forms.MouseEventHandler(this.lvJobs_MouseClick);

            this.lblTicked.Location  = new System.Drawing.Point(380, 6);
            this.lblTicked.Size      = new System.Drawing.Size(592, 32);
            this.lblTicked.Font      = btnFont;
            this.lblTicked.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.lblName.Text      = Lang.lgGroupName;
            this.lblName.Location  = new System.Drawing.Point(4, 432);
            this.lblName.Size      = new System.Drawing.Size(160, 32);
            this.lblName.Font      = btnFont;
            this.lblName.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.txtName.Location  = new System.Drawing.Point(168, 432);
            this.txtName.Size      = new System.Drawing.Size(400, 32);
            this.txtName.Font      = inputFont;

            this.pnlContent.Controls.AddRange(new System.Windows.Forms.Control[] {
                cboCrop, cboYear, lblTicked, lvGroups, lvJobs, lblName, txtName, btnUngroup, btnGroup, btnGroupClose });

            // ── Form ──────────────────────────────────────────────────────────
            this.ClientSize      = new System.Drawing.Size(980, 580);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Padding         = new System.Windows.Forms.Padding(2);
            this.BackColor       = System.Drawing.Color.White;
            this.TopMost         = true;
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font            = inputFont;
            this.Name            = "frmGroupJobs";
            this.Text            = Lang.lgGroupJobs;
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlTitle);
            this.Load += new System.EventHandler(this.frmGroupJobs_Load);

            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel    pnlTitle;
        private System.Windows.Forms.Label    lblTitle;
        private System.Windows.Forms.Panel    pnlContent;
        private System.Windows.Forms.ComboBox cboCrop;
        private System.Windows.Forms.ComboBox cboYear;
        private System.Windows.Forms.ListView lvGroups;
        private System.Windows.Forms.ListView lvJobs;
        private System.Windows.Forms.Label    lblTicked;
        private System.Windows.Forms.Label    lblName;
        private System.Windows.Forms.TextBox  txtName;
        private System.Windows.Forms.Button   btnUngroup;
        private System.Windows.Forms.Button   btnGroup;
        private System.Windows.Forms.Button   btnGroupClose;
    }
}
