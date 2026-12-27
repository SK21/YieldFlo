using YieldFlo.Language;

namespace YieldFlo.Forms
{
    partial class frmMenuJobs
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlTitle        = new System.Windows.Forms.Panel();
            this.lblTitle        = new System.Windows.Forms.Label();
            this.pnlContent      = new System.Windows.Forms.Panel();
            this.lvJobs          = new System.Windows.Forms.ListView();
            this.lblJobName      = new System.Windows.Forms.Label();
            this.txtJobName      = new System.Windows.Forms.TextBox();
            this.lblCropLabel    = new System.Windows.Forms.Label();
            this.cboCrop         = new System.Windows.Forms.ComboBox();
            this.lblHeaderLabel  = new System.Windows.Forms.Label();
            this.cboHeader       = new System.Windows.Forms.ComboBox();
            this.lblProfileLabel = new System.Windows.Forms.Label();
            this.cboProfile      = new System.Windows.Forms.ComboBox();
            this.lblFieldLabel   = new System.Windows.Forms.Label();
            this.cboField        = new System.Windows.Forms.ComboBox();
            this.lblNotesLabel   = new System.Windows.Forms.Label();
            this.txtNotes        = new System.Windows.Forms.TextBox();
            this.btnNew          = new System.Windows.Forms.Button();
            this.btnResume       = new System.Windows.Forms.Button();
            this.btnLoad         = new System.Windows.Forms.Button();
            this.btnSave         = new System.Windows.Forms.Button();
            this.btnDelete       = new System.Windows.Forms.Button();
            this.btnImport       = new System.Windows.Forms.Button();
            this.btnSplit        = new System.Windows.Forms.Button();
            this.btnScale        = new System.Windows.Forms.Button();
            this.btnGroups       = new System.Windows.Forms.Button();
            this.btnJobsClose    = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // ── Title bar ────────────────────────────────────────────────────
            this.pnlTitle.Dock   = System.Windows.Forms.DockStyle.Top;
            this.pnlTitle.Height = 48;

            this.lblTitle.Text      = Lang.lgTitleJobs;
            this.lblTitle.Font      = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(180, 200, 220);
            this.lblTitle.Dock      = System.Windows.Forms.DockStyle.Fill;
            this.lblTitle.AutoSize  = false;
            this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;

            this.pnlTitle.Controls.Add(this.lblTitle);

            // ── Content ───────────────────────────────────────────────────────
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Fill;

            var labelFont = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            var inputFont = new System.Drawing.Font("Microsoft Sans Serif", 14.25F);

            // ── List (top) ────────────────────────────────────────────────────
            // Column widths sized for their actual content, not a blanket scale-up:
            // Date/Acres are short fixed-format values that need real room (a
            // truncated date looks broken); Job Name/Status/Field are free text
            // that degrades gracefully via EndEllipsis, so they got a smaller bump.
            this.lvJobs.Location    = new System.Drawing.Point(4, 4);
            this.lvJobs.Size        = new System.Drawing.Size(740, 174);
            this.lvJobs.View        = System.Windows.Forms.View.Details;
            this.lvJobs.FullRowSelect   = true;
            this.lvJobs.MultiSelect     = false;
            this.lvJobs.HideSelection   = false;
            this.lvJobs.HeaderStyle     = System.Windows.Forms.ColumnHeaderStyle.Clickable;
            this.lvJobs.BorderStyle     = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lvJobs.Font        = inputFont;
            this.lvJobs.Columns.Add(Lang.lgColJobName, 210);
            this.lvJobs.Columns.Add(Lang.lgColStatus,  130);
            this.lvJobs.Columns.Add(Lang.lgColDate,    120);
            this.lvJobs.Columns.Add(Lang.lgColAcres,    75);
            this.lvJobs.Columns.Add(Lang.lgColField,   180);
            this.lvJobs.OwnerDraw = true;
            this.lvJobs.DrawColumnHeader += new System.Windows.Forms.DrawListViewColumnHeaderEventHandler(this.lvJobs_DrawColumnHeader);
            this.lvJobs.DrawSubItem      += new System.Windows.Forms.DrawListViewSubItemEventHandler(this.lvJobs_DrawSubItem);
            this.lvJobs.SelectedIndexChanged += new System.EventHandler(this.lvJobs_SelectedIndexChanged);
            this.lvJobs.ColumnClick          += new System.Windows.Forms.ColumnClickEventHandler(this.lvJobs_ColumnClick);

            // ── Edit fields ───────────────────────────────────────────────────
            this.lblJobName.Text     = Lang.lgJobName; this.lblJobName.Font = labelFont;
            this.lblJobName.Location = new System.Drawing.Point(8, 190); this.lblJobName.Size = new System.Drawing.Size(130, 26); this.lblJobName.AutoSize = false;
            this.txtJobName.Font     = inputFont;
            this.txtJobName.Location = new System.Drawing.Point(146, 186); this.txtJobName.Size = new System.Drawing.Size(586, 32);

            this.lblFieldLabel.Text     = Lang.lgField; this.lblFieldLabel.Font = labelFont;
            this.lblFieldLabel.Location = new System.Drawing.Point(8, 232); this.lblFieldLabel.Size = new System.Drawing.Size(130, 26); this.lblFieldLabel.AutoSize = false;
            this.cboField.Font          = inputFont;
            this.cboField.Location      = new System.Drawing.Point(146, 228); this.cboField.Size = new System.Drawing.Size(586, 32); this.cboField.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboField.SelectedIndexChanged += new System.EventHandler(this.cboField_SelectedIndexChanged);

            this.lblCropLabel.Text     = Lang.lgCrop; this.lblCropLabel.Font = labelFont;
            this.lblCropLabel.Location = new System.Drawing.Point(8, 274); this.lblCropLabel.Size = new System.Drawing.Size(130, 26); this.lblCropLabel.AutoSize = false;
            this.cboCrop.Font          = inputFont;
            this.cboCrop.Location      = new System.Drawing.Point(146, 270); this.cboCrop.Size = new System.Drawing.Size(586, 32); this.cboCrop.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;

            this.lblHeaderLabel.Text     = Lang.lgHeader; this.lblHeaderLabel.Font = labelFont;
            this.lblHeaderLabel.Location = new System.Drawing.Point(8, 316); this.lblHeaderLabel.Size = new System.Drawing.Size(130, 26); this.lblHeaderLabel.AutoSize = false;
            this.cboHeader.Font          = inputFont;
            this.cboHeader.Location      = new System.Drawing.Point(146, 312); this.cboHeader.Size = new System.Drawing.Size(586, 32); this.cboHeader.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;

            this.lblProfileLabel.Text     = Lang.lgProfile; this.lblProfileLabel.Font = labelFont;
            this.lblProfileLabel.Location = new System.Drawing.Point(8, 358); this.lblProfileLabel.Size = new System.Drawing.Size(130, 26); this.lblProfileLabel.AutoSize = false;
            this.cboProfile.Font          = inputFont;
            this.cboProfile.Location      = new System.Drawing.Point(146, 354); this.cboProfile.Size = new System.Drawing.Size(586, 32); this.cboProfile.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;

            this.lblNotesLabel.Text     = Lang.lgNotes; this.lblNotesLabel.Font = labelFont;
            this.lblNotesLabel.Location = new System.Drawing.Point(8, 400); this.lblNotesLabel.Size = new System.Drawing.Size(130, 26); this.lblNotesLabel.AutoSize = false;
            this.txtNotes.Font          = inputFont;
            this.txtNotes.Location      = new System.Drawing.Point(146, 396); this.txtNotes.Size = new System.Drawing.Size(586, 68);
            this.txtNotes.Multiline     = true;
            this.txtNotes.ScrollBars    = System.Windows.Forms.ScrollBars.Vertical;

            // ── Bottom rows: New / Resume / Load / Save / Delete, Import / Split / Scale / Group / Close ──
            this.btnNew.Text      = Lang.lgNew;      this.btnNew.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnNew.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNew.Size      = new System.Drawing.Size(143, 44); this.btnNew.Location = new System.Drawing.Point(4, 476);
            this.btnNew.Click    += new System.EventHandler(this.btnNew_Click);

            this.btnResume.Text      = Lang.lgResume; this.btnResume.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnResume.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnResume.Size      = new System.Drawing.Size(143, 44); this.btnResume.Location = new System.Drawing.Point(153, 476);
            this.btnResume.Enabled   = false;
            this.btnResume.Click    += new System.EventHandler(this.btnResume_Click);

            this.btnLoad.Text      = Lang.lgLoad;    this.btnLoad.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnLoad.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLoad.Size      = new System.Drawing.Size(143, 44); this.btnLoad.Location = new System.Drawing.Point(302, 476);
            this.btnLoad.Enabled   = false;
            this.btnLoad.Click    += new System.EventHandler(this.btnLoad_Click);

            this.btnSave.Text      = Lang.lgSave;    this.btnSave.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.Size      = new System.Drawing.Size(143, 44); this.btnSave.Location = new System.Drawing.Point(451, 476);
            this.btnSave.Enabled   = false;
            this.btnSave.Click    += new System.EventHandler(this.btnSave_Click);

            this.btnDelete.Text      = Lang.lgDelete; this.btnDelete.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnDelete.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDelete.Size      = new System.Drawing.Size(143, 44); this.btnDelete.Location = new System.Drawing.Point(600, 476);
            this.btnDelete.Enabled   = false;
            this.btnDelete.Click    += new System.EventHandler(this.btnDelete_Click);

            this.btnImport.Text      = Lang.lgTitleImportJobs; this.btnImport.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnImport.Size      = new System.Drawing.Size(143, 44); this.btnImport.Location = new System.Drawing.Point(4, 526);
            this.btnImport.Click    += new System.EventHandler(this.btnImport_Click);

            this.btnSplit.Text      = Lang.lgSplitJob; this.btnSplit.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnSplit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSplit.Size      = new System.Drawing.Size(143, 44); this.btnSplit.Location = new System.Drawing.Point(153, 526);
            this.btnSplit.Enabled   = false;
            this.btnSplit.Click    += new System.EventHandler(this.btnSplit_Click);
            this.btnDelete.EnabledChanged += (s, e) => btnSplit.Enabled = btnDelete.Enabled;    // both need a job

            this.btnScale.Text      = Lang.lgScaleWeights; this.btnScale.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnScale.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnScale.Size      = new System.Drawing.Size(143, 44); this.btnScale.Location = new System.Drawing.Point(302, 526);
            this.btnScale.Click    += new System.EventHandler(this.btnScale_Click);

            this.btnGroups.Text      = Lang.lgGroupJobs; this.btnGroups.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnGroups.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnGroups.Size      = new System.Drawing.Size(143, 44); this.btnGroups.Location = new System.Drawing.Point(451, 526);
            this.btnGroups.Click    += new System.EventHandler(this.btnGroups_Click);

            this.btnJobsClose.Text      = Lang.lgClose; this.btnJobsClose.Font      = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);
            this.btnJobsClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnJobsClose.Size      = new System.Drawing.Size(143, 44); this.btnJobsClose.Location = new System.Drawing.Point(600, 526);
            this.btnJobsClose.Click    += new System.EventHandler(this.btnJobsClose_Click);

            this.pnlContent.Controls.AddRange(new System.Windows.Forms.Control[] {
                lvJobs,
                lblJobName, txtJobName, lblFieldLabel, cboField,
                lblCropLabel, cboCrop, lblHeaderLabel, cboHeader, lblProfileLabel, cboProfile,
                lblNotesLabel, txtNotes,
                btnNew, btnResume, btnLoad, btnSave, btnDelete, btnImport, btnSplit, btnScale, btnGroups, btnJobsClose });

            // ── Form ──────────────────────────────────────────────────────────
            this.ClientSize      = new System.Drawing.Size(752, 628);
            this.MinimumSize     = new System.Drawing.Size(752, 628);
            this.MaximumSize     = new System.Drawing.Size(752, 628);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Padding         = new System.Windows.Forms.Padding(2);
            this.BackColor       = System.Drawing.Color.White;
            this.TopMost         = true;
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font            = new System.Drawing.Font("Microsoft Sans Serif", 14.25F);
            this.Name            = "frmMenuJobs";
            this.Text            = Lang.lgTitleJobs;
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlTitle);
            this.Load += new System.EventHandler(this.frmMenuJobs_Load);

            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel    pnlTitle;
        private System.Windows.Forms.Label    lblTitle;
        private System.Windows.Forms.Panel    pnlContent;
        private System.Windows.Forms.ListView lvJobs;
        private System.Windows.Forms.Label    lblJobName;
        private System.Windows.Forms.TextBox  txtJobName;
        private System.Windows.Forms.Label    lblCropLabel;
        private System.Windows.Forms.ComboBox cboCrop;
        private System.Windows.Forms.Label    lblHeaderLabel;
        private System.Windows.Forms.ComboBox cboHeader;
        private System.Windows.Forms.Label    lblProfileLabel;
        private System.Windows.Forms.ComboBox cboProfile;
        private System.Windows.Forms.Label    lblFieldLabel;
        private System.Windows.Forms.ComboBox cboField;
        private System.Windows.Forms.Label    lblNotesLabel;
        private System.Windows.Forms.TextBox  txtNotes;
        private System.Windows.Forms.Button   btnNew;
        private System.Windows.Forms.Button   btnResume;
        private System.Windows.Forms.Button   btnLoad;
        private System.Windows.Forms.Button   btnSave;
        private System.Windows.Forms.Button   btnDelete;
        private System.Windows.Forms.Button   btnImport;
        private System.Windows.Forms.Button   btnSplit;
        private System.Windows.Forms.Button   btnScale;
        private System.Windows.Forms.Button   btnGroups;
        private System.Windows.Forms.Button   btnJobsClose;
    }
}
