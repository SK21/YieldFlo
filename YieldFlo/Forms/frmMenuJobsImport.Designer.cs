using YieldFlo.Language;

namespace YieldFlo.Forms
{
    partial class frmMenuJobsImport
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
            this.lblFrom        = new System.Windows.Forms.Label();
            this.cboYear        = new System.Windows.Forms.ComboBox();
            this.lvJobs         = new System.Windows.Forms.ListView();
            this.btnAll         = new System.Windows.Forms.Button();
            this.btnNone        = new System.Windows.Forms.Button();
            this.btnImport      = new System.Windows.Forms.Button();
            this.btnImportClose = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // ── Title bar ────────────────────────────────────────────────────
            this.pnlTitle.Dock   = System.Windows.Forms.DockStyle.Top;
            this.pnlTitle.Height = 48;

            this.lblTitle.Text      = Lang.lgTitleImportJobs;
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

            this.lblFrom.Location     = new System.Drawing.Point(8, 10);
            this.lblFrom.Size         = new System.Drawing.Size(690, 26);
            this.lblFrom.Font         = btnFont;
            this.lblFrom.AutoEllipsis = true;

            this.cboYear.Location      = new System.Drawing.Point(712, 6);
            this.cboYear.Size          = new System.Drawing.Size(180, 32);
            this.cboYear.Font          = inputFont;
            this.cboYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboYear.SelectedIndexChanged += new System.EventHandler(this.cboYear_SelectedIndexChanged);

            this.lvJobs.Location      = new System.Drawing.Point(4, 44);
            this.lvJobs.Size          = new System.Drawing.Size(888, 420);
            this.lvJobs.Font          = inputFont;
            this.lvJobs.View          = System.Windows.Forms.View.Details;
            this.lvJobs.CheckBoxes    = true;
            this.lvJobs.FullRowSelect = true;
            this.lvJobs.MultiSelect   = false;
            this.lvJobs.BorderStyle   = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lvJobs.HeaderStyle   = System.Windows.Forms.ColumnHeaderStyle.Clickable;
            this.lvJobs.ColumnClick  += new System.Windows.Forms.ColumnClickEventHandler(this.lvJobs_ColumnClick);
            this.lvJobs.ItemCheck    += new System.Windows.Forms.ItemCheckEventHandler(this.lvJobs_ItemCheck);
            this.lvJobs.MouseClick   += new System.Windows.Forms.MouseEventHandler(this.lvJobs_MouseClick);

            this.btnAll.Text      = Lang.lgSelectAll; this.btnAll.Font = btnFont;
            this.btnAll.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAll.Location  = new System.Drawing.Point(4, 474); this.btnAll.Size = new System.Drawing.Size(180, 48);
            this.btnAll.Click    += new System.EventHandler(this.btnAll_Click);

            this.btnNone.Text      = Lang.lgSelectNone; this.btnNone.Font = btnFont;
            this.btnNone.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNone.Location  = new System.Drawing.Point(192, 474); this.btnNone.Size = new System.Drawing.Size(180, 48);
            this.btnNone.Click    += new System.EventHandler(this.btnNone_Click);

            this.btnImport.Text      = Lang.lgImport; this.btnImport.Font = btnFont;
            this.btnImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnImport.Location  = new System.Drawing.Point(524, 474); this.btnImport.Size = new System.Drawing.Size(180, 48);
            this.btnImport.Click    += new System.EventHandler(this.btnImport_Click);

            this.btnImportClose.Text      = Lang.lgClose; this.btnImportClose.Font = btnFont;
            this.btnImportClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnImportClose.Location  = new System.Drawing.Point(712, 474); this.btnImportClose.Size = new System.Drawing.Size(180, 48);
            this.btnImportClose.Click    += new System.EventHandler(this.btnImportClose_Click);

            this.pnlContent.Controls.AddRange(new System.Windows.Forms.Control[] {
                lblFrom, cboYear, lvJobs, btnAll, btnNone, btnImport, btnImportClose });

            // ── Form ──────────────────────────────────────────────────────────
            this.ClientSize      = new System.Drawing.Size(900, 580);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Padding         = new System.Windows.Forms.Padding(2);
            this.BackColor       = System.Drawing.Color.White;
            this.TopMost         = true;
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font            = inputFont;
            this.Name            = "frmMenuJobsImport";
            this.Text            = Lang.lgTitleImportJobs;
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlTitle);
            this.Load += new System.EventHandler(this.frmMenuJobsImport_Load);

            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel    pnlTitle;
        private System.Windows.Forms.Label    lblTitle;
        private System.Windows.Forms.Panel    pnlContent;
        private System.Windows.Forms.Label    lblFrom;
        private System.Windows.Forms.ComboBox cboYear;
        private System.Windows.Forms.ListView lvJobs;
        private System.Windows.Forms.Button   btnAll;
        private System.Windows.Forms.Button   btnNone;
        private System.Windows.Forms.Button   btnImport;
        private System.Windows.Forms.Button   btnImportClose;
    }
}
