using YieldFlo.Language;

namespace YieldFlo.Forms
{
    partial class frmSplitJob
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
            this.lblJob         = new System.Windows.Forms.Label();
            this.lvParts        = new System.Windows.Forms.ListView();
            this.gmap           = new GMap.NET.WindowsForms.GMapControl();
            this.btnZoomIn      = new System.Windows.Forms.Button();
            this.btnZoomOut     = new System.Windows.Forms.Button();
            this.btnZoomAll     = new System.Windows.Forms.Button();
            this.lblHint        = new System.Windows.Forms.Label();
            this.lblName        = new System.Windows.Forms.Label();
            this.txtName        = new System.Windows.Forms.TextBox();
            this.lblField       = new System.Windows.Forms.Label();
            this.cboField       = new System.Windows.Forms.ComboBox();
            this.lblCrop        = new System.Windows.Forms.Label();
            this.cboCrop        = new System.Windows.Forms.ComboBox();
            this.btnSplit       = new System.Windows.Forms.Button();
            this.btnJoin        = new System.Windows.Forms.Button();
            this.btnSplitClose  = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // ── Title bar ────────────────────────────────────────────────────
            this.pnlTitle.Dock   = System.Windows.Forms.DockStyle.Top;
            this.pnlTitle.Height = 48;

            this.lblTitle.Text      = Lang.lgSplitJob;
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

            void Lbl(System.Windows.Forms.Label lbl, string text, int x, int y, int w)
            {
                lbl.Text      = text;
                lbl.Font      = btnFont;
                lbl.Location  = new System.Drawing.Point(x, y);
                lbl.Size      = new System.Drawing.Size(w, 28);
                lbl.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
                lbl.AutoEllipsis = true;
            }
            Lbl(this.lblJob,   "",                 4,   6,   540);
            Lbl(this.lblHint,  "",                 4,   372, 540);
            Lbl(this.lblName,  Lang.lgSplitNewJob, 4,   412, 110);
            Lbl(this.lblField, Lang.lgFieldColon,  388, 412, 70);
            Lbl(this.lblCrop,  Lang.lgCrop,        700, 412, 70);

            this.txtName.Location = new System.Drawing.Point(116, 410);
            this.txtName.Size     = new System.Drawing.Size(260, 32);
            this.txtName.Font     = inputFont;

            this.cboField.Location      = new System.Drawing.Point(460, 410);
            this.cboField.Size          = new System.Drawing.Size(228, 32);
            this.cboField.Font          = inputFont;
            this.cboField.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;

            this.cboCrop.Location      = new System.Drawing.Point(772, 410);
            this.cboCrop.Size          = new System.Drawing.Size(200, 32);
            this.cboCrop.Font          = inputFont;
            this.cboCrop.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;

            this.gmap.Location = new System.Drawing.Point(560, 40);
            this.gmap.Size     = new System.Drawing.Size(412, 362);

            void Btn(System.Windows.Forms.Button btn, string text, int x, int y, int w, int h, System.EventHandler click)
            {
                btn.Text      = text;
                btn.Font      = btnFont;
                btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
                btn.Location  = new System.Drawing.Point(x, y);
                btn.Size      = new System.Drawing.Size(w, h);
                btn.Click    += click;
            }
            Btn(this.btnZoomAll,    Lang.lgSplitMapAll, 716, 2, 100, 34, this.btnZoomAll_Click);
            Btn(this.btnZoomOut,    "─",               824, 2,   70,  34, this.btnZoomOut_Click);
            Btn(this.btnZoomIn,     "+",               902, 2,   70,  34, this.btnZoomIn_Click);
            Btn(this.btnJoin,       Lang.lgJoinBack,   4,   456, 180, 48, this.btnJoin_Click);
            Btn(this.btnSplit,      Lang.lgSplit,      604, 456, 180, 48, this.btnSplit_Click);
            Btn(this.btnSplitClose, Lang.lgClose,      792, 456, 180, 48, this.btnSplitClose_Click);

            this.lvParts.Location      = new System.Drawing.Point(4, 40);
            this.lvParts.Size          = new System.Drawing.Size(548, 326);
            this.lvParts.Font          = inputFont;
            this.lvParts.View          = System.Windows.Forms.View.Details;
            this.lvParts.CheckBoxes    = true;
            this.lvParts.FullRowSelect = true;
            this.lvParts.MultiSelect   = false;
            this.lvParts.BorderStyle   = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lvParts.HeaderStyle   = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            this.lvParts.ItemCheck    += new System.Windows.Forms.ItemCheckEventHandler(this.lvParts_ItemCheck);
            this.lvParts.ItemChecked  += new System.Windows.Forms.ItemCheckedEventHandler(this.lvParts_ItemChecked);
            this.lvParts.MouseClick   += new System.Windows.Forms.MouseEventHandler(this.lvParts_MouseClick);

            this.pnlContent.Controls.AddRange(new System.Windows.Forms.Control[] {
                lblJob, lvParts, btnZoomAll, btnZoomOut, btnZoomIn, gmap, lblHint, lblName, txtName, lblField, cboField, lblCrop, cboCrop,
                btnJoin, btnSplit, btnSplitClose });

            // ── Form ──────────────────────────────────────────────────────────
            this.ClientSize      = new System.Drawing.Size(980, 562);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Padding         = new System.Windows.Forms.Padding(2);
            this.BackColor       = System.Drawing.Color.White;
            this.TopMost         = true;
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font            = inputFont;
            this.Name            = "frmSplitJob";
            this.Text            = Lang.lgSplitJob;
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlTitle);
            this.Load += new System.EventHandler(this.frmSplitJob_Load);

            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel    pnlTitle;
        private System.Windows.Forms.Label    lblTitle;
        private System.Windows.Forms.Panel    pnlContent;
        private System.Windows.Forms.Label lblJob;
        private System.Windows.Forms.ListView lvParts;
        private GMap.NET.WindowsForms.GMapControl gmap;
        private System.Windows.Forms.Button btnZoomAll;
        private System.Windows.Forms.Button btnZoomIn;
        private System.Windows.Forms.Button btnZoomOut;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblField;
        private System.Windows.Forms.ComboBox cboField;
        private System.Windows.Forms.Label lblCrop;
        private System.Windows.Forms.ComboBox cboCrop;
        private System.Windows.Forms.Button btnSplit;
        private System.Windows.Forms.Button btnJoin;
        private System.Windows.Forms.Button btnSplitClose;
    }
}
