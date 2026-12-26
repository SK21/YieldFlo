using YieldFlo.Language;

namespace YieldFlo.Forms
{
    partial class frmYieldMap
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.gmap          = new GMap.NET.WindowsForms.GMapControl();
            this.pnlMiniBar    = new System.Windows.Forms.Panel();
            this.lblMiniJob    = new System.Windows.Forms.Label();
            this.btnZoomOut    = new System.Windows.Forms.Button();
            this.btnZoomIn     = new System.Windows.Forms.Button();
            this.btnMiniClose  = new System.Windows.Forms.Button();
            this.pnlToolbar       = new System.Windows.Forms.Panel();
            this.cboJob           = new System.Windows.Forms.ComboBox();
            this.cboYear          = new System.Windows.Forms.ComboBox();
            this.btnZoomOutFull   = new System.Windows.Forms.Button();
            this.btnZoomInFull    = new System.Windows.Forms.Button();
            this.btnFollow        = new System.Windows.Forms.Button();
            this.btnPrint      = new System.Windows.Forms.Button();
            this.btnRecalc     = new System.Windows.Forms.Button();
            this.btnClose      = new System.Windows.Forms.Button();
            this.picLegend     = new System.Windows.Forms.PictureBox();

            this.SuspendLayout();

            // ── GMap ──────────────────────────────────────────────────────────
            this.gmap.Bounds         = new System.Drawing.Rectangle(0, 44, 300, 270);
            this.gmap.CanDragMap     = false;
            this.gmap.MouseDown     += new System.Windows.Forms.MouseEventHandler(this.Gmap_MouseDown);
            this.gmap.MouseUp       += new System.Windows.Forms.MouseEventHandler(this.Gmap_MouseUp);

            // ── Mini bar (title bar + drag + zoom, mini mode only) ────────────
            this.pnlMiniBar.BackColor  = System.Drawing.Color.FromArgb(20, 30, 40);
            this.pnlMiniBar.Bounds     = new System.Drawing.Rectangle(0, 0, 300, 44);

            this.lblMiniJob.AutoSize   = false;
            this.lblMiniJob.Bounds     = new System.Drawing.Rectangle(4, 6, 172, 32);
            this.lblMiniJob.ForeColor  = System.Drawing.Color.Silver;
            this.lblMiniJob.Font       = new System.Drawing.Font("Microsoft Sans Serif", 11F);
            this.lblMiniJob.TextAlign  = System.Drawing.ContentAlignment.MiddleLeft;

            var miniBtn = new System.Drawing.Font("Microsoft Sans Serif", 14F, System.Drawing.FontStyle.Bold);

            this.btnZoomOut.Text      = "\u2212";
            this.btnZoomOut.Font      = miniBtn;
            this.btnZoomOut.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnZoomOut.FlatAppearance.BorderSize = 0;
            this.btnZoomOut.BackColor = System.Drawing.Color.FromArgb(40, 55, 70);
            this.btnZoomOut.ForeColor = System.Drawing.Color.White;
            this.btnZoomOut.Size      = new System.Drawing.Size(32, 32);
            this.btnZoomOut.Location  = new System.Drawing.Point(184, 6);
            this.btnZoomOut.Click    += new System.EventHandler(this.btnZoomOut_Click);

            this.btnZoomIn.Text      = "+";
            this.btnZoomIn.Font      = miniBtn;
            this.btnZoomIn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnZoomIn.FlatAppearance.BorderSize = 0;
            this.btnZoomIn.BackColor = System.Drawing.Color.FromArgb(40, 55, 70);
            this.btnZoomIn.ForeColor = System.Drawing.Color.White;
            this.btnZoomIn.Size      = new System.Drawing.Size(32, 32);
            this.btnZoomIn.Location  = new System.Drawing.Point(224, 6);
            this.btnZoomIn.Click    += new System.EventHandler(this.btnZoomIn_Click);

            this.btnMiniClose.Text      = "\u00d7";
            this.btnMiniClose.Font      = miniBtn;
            this.btnMiniClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnMiniClose.FlatAppearance.BorderSize = 0;
            this.btnMiniClose.BackColor = System.Drawing.Color.FromArgb(100, 30, 30);
            this.btnMiniClose.ForeColor = System.Drawing.Color.White;
            this.btnMiniClose.Size      = new System.Drawing.Size(32, 32);
            this.btnMiniClose.Location  = new System.Drawing.Point(264, 6);
            this.btnMiniClose.Click    += new System.EventHandler(this.btnMiniClose_Click);

            // Wire drag on bar and label (buttons absorb their own clicks)
            this.pnlMiniBar.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pnlMiniBar_MouseDown);
            this.pnlMiniBar.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pnlMiniBar_MouseMove);
            this.pnlMiniBar.MouseUp   += new System.Windows.Forms.MouseEventHandler(this.pnlMiniBar_MouseUp);
            this.lblMiniJob.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pnlMiniBar_MouseDown);
            this.lblMiniJob.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pnlMiniBar_MouseMove);
            this.lblMiniJob.MouseUp   += new System.Windows.Forms.MouseEventHandler(this.pnlMiniBar_MouseUp);

            this.pnlMiniBar.Controls.Add(this.lblMiniJob);
            this.pnlMiniBar.Controls.Add(this.btnZoomOut);
            this.pnlMiniBar.Controls.Add(this.btnZoomIn);
            this.pnlMiniBar.Controls.Add(this.btnMiniClose);

            // ── Toolbar (full mode only) ───────────────────────────────────────
            var btnFont = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Bold);

            this.pnlToolbar.BackColor = System.Drawing.Color.FromArgb(25, 35, 50);
            this.pnlToolbar.Bounds    = new System.Drawing.Rectangle(0, 0, 800, 48);
            this.pnlToolbar.Visible   = false;

            this.cboYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboYear.Font          = new System.Drawing.Font("Microsoft Sans Serif", 14.25F);
            this.cboYear.BackColor     = System.Drawing.Color.FromArgb(50, 60, 75);
            this.cboYear.ForeColor     = System.Drawing.Color.White;
            this.cboYear.Visible       = false;
            this.cboYear.SelectedIndexChanged += new System.EventHandler(this.cboYear_SelectedIndexChanged);

            this.cboJob.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboJob.Font          = new System.Drawing.Font("Microsoft Sans Serif", 14.25F);
            this.cboJob.BackColor     = System.Drawing.Color.FromArgb(50, 60, 75);
            this.cboJob.ForeColor     = System.Drawing.Color.White;
            this.cboJob.Bounds        = new System.Drawing.Rectangle(8, 6, 380, 36);
            this.cboJob.SelectedIndexChanged += new System.EventHandler(this.cboJob_SelectedIndexChanged);

            this.btnZoomOutFull.Text      = "\u2212";
            this.btnZoomOutFull.Font      = btnFont;
            this.btnZoomOutFull.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnZoomOutFull.FlatAppearance.BorderSize = 0;
            this.btnZoomOutFull.BackColor = System.Drawing.Color.FromArgb(50, 65, 85);
            this.btnZoomOutFull.ForeColor = System.Drawing.Color.White;
            this.btnZoomOutFull.Size      = new System.Drawing.Size(44, 36);
            this.btnZoomOutFull.Location  = new System.Drawing.Point(700, 6);  // repositioned by SetMiniMode
            this.btnZoomOutFull.Click    += new System.EventHandler(this.btnZoomOut_Click);

            this.btnZoomInFull.Text      = "+";
            this.btnZoomInFull.Font      = btnFont;
            this.btnZoomInFull.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnZoomInFull.FlatAppearance.BorderSize = 0;
            this.btnZoomInFull.BackColor = System.Drawing.Color.FromArgb(50, 65, 85);
            this.btnZoomInFull.ForeColor = System.Drawing.Color.White;
            this.btnZoomInFull.Size      = new System.Drawing.Size(44, 36);
            this.btnZoomInFull.Location  = new System.Drawing.Point(740, 6);  // repositioned by SetMiniMode
            this.btnZoomInFull.Click    += new System.EventHandler(this.btnZoomIn_Click);

            this.btnFollow.Text      = "\u25B2";
            this.btnFollow.Font      = btnFont;
            this.btnFollow.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFollow.FlatAppearance.BorderSize = 0;
            this.btnFollow.BackColor = System.Drawing.Color.FromArgb(50, 65, 85);
            this.btnFollow.ForeColor = System.Drawing.Color.White;
            this.btnFollow.Size      = new System.Drawing.Size(44, 36);
            this.btnFollow.Location  = new System.Drawing.Point(444, 6);  // repositioned by SetMiniMode
            this.btnFollow.Click    += new System.EventHandler(this.btnFollow_Click);

            this.btnPrint.Text      = Lang.lgPrint;
            this.btnPrint.Font      = btnFont;
            this.btnPrint.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPrint.FlatAppearance.BorderSize = 0;
            this.btnPrint.BackColor = System.Drawing.Color.FromArgb(0, 70, 130);
            this.btnPrint.ForeColor = System.Drawing.Color.White;
            this.btnPrint.Size      = new System.Drawing.Size(100, 36);
            this.btnPrint.Location  = new System.Drawing.Point(640, 6);
            this.btnPrint.Click    += new System.EventHandler(this.btnPrint_Click);

            this.btnRecalc.Text      = Lang.lgRecalcMap;
            this.btnRecalc.Font      = btnFont;
            this.btnRecalc.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRecalc.FlatAppearance.BorderSize = 0;
            this.btnRecalc.BackColor = System.Drawing.Color.FromArgb(120, 85, 0);
            this.btnRecalc.ForeColor = System.Drawing.Color.White;
            this.btnRecalc.Size      = new System.Drawing.Size(210, 36);
            this.btnRecalc.Location  = new System.Drawing.Point(494, 6);  // repositioned by SetMiniMode
            this.btnRecalc.Click    += new System.EventHandler(this.btnRecalc_Click);

            this.btnClose.Text      = Lang.lgClose;
            this.btnClose.Font      = btnFont;
            this.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClose.FlatAppearance.BorderSize = 0;
            this.btnClose.BackColor = System.Drawing.Color.FromArgb(80, 30, 30);
            this.btnClose.ForeColor = System.Drawing.Color.White;
            this.btnClose.Size      = new System.Drawing.Size(100, 36);
            this.btnClose.Location  = new System.Drawing.Point(724, 6);
            this.btnClose.Click    += new System.EventHandler(this.btnClose_Click);

            this.pnlToolbar.Controls.AddRange(new System.Windows.Forms.Control[] {
                cboYear, cboJob, btnFollow, btnZoomOutFull, btnZoomInFull, btnPrint, btnRecalc, btnClose });

            // ── Legend (full mode only) ────────────────────────────────────────
            this.picLegend.SizeMode = System.Windows.Forms.PictureBoxSizeMode.AutoSize;
            this.picLegend.Visible  = false;
            this.gmap.Controls.Add(this.picLegend);


            // ── Form (starts in mini size, SetMiniMode will resize) ───────────
            this.ClientSize      = new System.Drawing.Size(300, 314);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Padding         = new System.Windows.Forms.Padding(0);
            this.BackColor       = System.Drawing.Color.Black;
            this.TopMost         = true;
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Name            = "frmYieldMap";
            this.Text            = Lang.lgTitleYieldMap;
            this.Controls.AddRange(new System.Windows.Forms.Control[] {
                gmap, pnlMiniBar, pnlToolbar });
            this.Load += new System.EventHandler(this.frmYieldMap_Load);

            this.ResumeLayout(false);
        }

        private GMap.NET.WindowsForms.GMapControl gmap;
        private System.Windows.Forms.Panel   pnlMiniBar;
        private System.Windows.Forms.Label   lblMiniJob;
        private System.Windows.Forms.Button  btnZoomOut;
        private System.Windows.Forms.Button  btnZoomIn;
        private System.Windows.Forms.Button  btnMiniClose;
        private System.Windows.Forms.Panel    pnlToolbar;
        private System.Windows.Forms.ComboBox cboYear;
        private System.Windows.Forms.ComboBox cboJob;
        private System.Windows.Forms.Button   btnZoomOutFull;
        private System.Windows.Forms.Button   btnZoomInFull;
        private System.Windows.Forms.Button   btnFollow;
        private System.Windows.Forms.Button   btnPrint;
        private System.Windows.Forms.Button   btnRecalc;
        private System.Windows.Forms.Button   btnClose;
        private System.Windows.Forms.PictureBox picLegend;
    }
}
