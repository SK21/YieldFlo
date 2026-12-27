using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using YieldFlo.Classes;
using YieldFlo.Database;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    /// <summary>
    /// Lists the jobs of another combine's database, to accept or reject before any is copied.
    /// </summary>
    public partial class frmMenuJobsImport : Form
    {
        /// <summary>Something was copied, so the lists behind this form are out of date.</summary>
        public bool Imported { get; private set; }

        private readonly JobImporter _importer;
        private readonly YearFilter _years = new YearFilter(shared: false);
        private readonly HashSet<ImportJob> _ticked = new HashSet<ImportJob>();
        private bool _filling;
        private int  _sortCol = 0;          // date, oldest first, then field name
        private bool _sortAsc = true;

        private bool  _dragging;
        private Point _dragStart;

        public frmMenuJobsImport(JobImporter importer)
        {
            _importer = importer;
            InitializeComponent();
            Core.Tls.FitText(this);
        }

        private void frmMenuJobsImport_Load(object sender, EventArgs e)
        {
            ApplyTheme();
            FormPositions.Restore(this);
            this.FormClosed += (s2, ev2) => FormPositions.Save(this);
            foreach (Control c in new Control[] { pnlTitle, lblTitle })
            {
                c.MouseDown += (s, ev) => { if (ev.Button == MouseButtons.Left) { _dragging = true; _dragStart = ev.Location; } };
                c.MouseMove += (s, ev) => { if (_dragging) { Left += ev.X - _dragStart.X; Top += ev.Y - _dragStart.Y; } };
                c.MouseUp   += (s, ev) => _dragging = false;
            }

            lvJobs.Columns.Add(Lang.lgColDate,    142);     // includes the tick box
            lvJobs.Columns.Add(Lang.lgColField,   160);
            lvJobs.Columns.Add(Lang.lgColJobName, 160);
            lvJobs.Columns.Add(Lang.lgColCrop,    100);
            lvJobs.Columns.Add(Props.AreaUnit,     75, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Props.MassUnit,     90, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Lang.lgColStatus,  135);
            lvJobs.StateImageList = TickBoxes(28);

            StartOver();
        }

        private void ApplyTheme()
        {
            var back = Properties.Settings.Default.MainBackColour;
            var fore = Properties.Settings.Default.MainForeColour;
            var ctrl = Color.FromArgb(60, 60, 60);
            pnlTitle.BackColor   = back;
            pnlContent.BackColor = back;
            lblTitle.ForeColor   = Color.FromArgb(180, 200, 220);
            lvJobs.BackColor     = ctrl;
            lvJobs.ForeColor     = Color.White;
            cboYear.BackColor    = ctrl;
            cboYear.ForeColor    = Color.White;
            lblFrom.ForeColor    = fore;
            foreach (Control c in pnlContent.Controls)
                if (c is Button btn) { btn.BackColor = ctrl; btn.ForeColor = Color.White; }
            btnImport.BackColor = Color.FromArgb(0, 90, 0);
        }

        // Windows' own tick boxes are too small to see on a tablet.
        internal static ImageList TickBoxes(int size)
        {
            var list = new ImageList { ImageSize = new Size(size, size), ColorDepth = ColorDepth.Depth32Bit };
            foreach (bool on in new[] { false, true })
            {
                var bmp = new Bitmap(size, size);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    var box = new Rectangle(3, 3, size - 7, size - 7);
                    using (var fill = new SolidBrush(on ? Color.FromArgb(0, 120, 0) : Color.FromArgb(40, 40, 40)))
                        g.FillRectangle(fill, box);
                    using (var pen = new Pen(Color.White, 2)) g.DrawRectangle(pen, box);
                    if (on)
                        using (var pen = new Pen(Color.White, 3))
                            g.DrawLines(pen, new[] { new PointF(size * .26f, size * .5f), new PointF(size * .43f, size * .68f), new PointF(size * .74f, size * .3f) });
                }
                list.Images.Add(bmp);
            }
            return list;
        }

        /// <summary>Lists the jobs as they are now, with only the new ones ticked.</summary>
        private void StartOver()
        {
            _ticked.Clear();
            foreach (var j in _importer.Jobs)
                if (j.State == ImportState.New) _ticked.Add(j);

            lblFrom.Text = string.Format(Lang.lgImportFrom,
                string.Join(", ", _importer.Jobs.Select(j => j.Combine).Distinct()));

            _filling = true;
            _years.Fill(cboYear, _importer.Jobs.Select(j => j.Date).ToList());
            _filling = false;
            cboYear.Visible = _years.HasChoice;
            FillList();
        }

        private void FillList()
        {
            _filling = true;
            lvJobs.BeginUpdate();
            lvJobs.Items.Clear();
            foreach (var j in Sorted(_importer.Jobs.Where(x => _years.Shows(x.Date))))
            {
                var item = new ListViewItem(j.Date) { Tag = j };
                item.SubItems.Add(j.Field);
                item.SubItems.Add(j.Name);
                item.SubItems.Add(j.Crop);
                item.SubItems.Add(Props.DisplayArea(j.Ha).ToString("N1"));
                item.SubItems.Add(Props.DisplayMass(j.Kg, j.TestWeight).ToString(Props.IsMetric ? "N1" : "N0"));
                item.SubItems.Add(StateText(j.State));
                if (j.IsHere || j.State == ImportState.NoData) item.ForeColor = Color.Silver;
                if (j.State == ImportState.Changed) item.ForeColor = Color.Orange;
                item.Checked = _ticked.Contains(j);
                lvJobs.Items.Add(item);
            }
            lvJobs.EndUpdate();
            _filling = false;
            btnImport.Enabled = btnAll.Enabled = btnNone.Enabled = lvJobs.Items.Count > 0;
        }

        // The importer's own order is oldest first, then field name; OrderBy keeps it for ties.
        private IEnumerable<ImportJob> Sorted(IEnumerable<ImportJob> jobs)
        {
            var text = StringComparer.CurrentCultureIgnoreCase;
            IEnumerable<ImportJob> up;
            switch (_sortCol)
            {
                case 1:  up = jobs.OrderBy(j => j.Field, text); break;
                case 2:  up = jobs.OrderBy(j => j.Name, text); break;
                case 3:  up = jobs.OrderBy(j => j.Crop, text); break;
                case 4:  up = jobs.OrderBy(j => j.Ha); break;
                case 5:  up = jobs.OrderBy(j => Props.DisplayMass(j.Kg, j.TestWeight)); break;
                case 6:  up = jobs.OrderBy(j => StateText(j.State), text); break;
                default: up = jobs; break;      // the date
            }
            return _sortAsc ? up : up.Reverse();
        }

        private static string StateText(ImportState state)
        {
            switch (state)
            {
                case ImportState.Changed:  return Lang.lgImportChanged;
                case ImportState.Imported: return Lang.lgImportImported;
                case ImportState.Existing: return Lang.lgImportExisting;
                case ImportState.Rejected: return Lang.lgImportRejected;
                case ImportState.NoData:   return Lang.lgImportNoData;
                default:                   return Lang.lgStatusNew;
            }
        }

        private void lvJobs_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            _sortAsc = _sortCol != e.Column || !_sortAsc;
            _sortCol = e.Column;
            FillList();
        }

        private void lvJobs_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_filling) return;
            var j = (ImportJob)lvJobs.Items[e.Index].Tag;
            if (j.IsHere) e.NewValue = CheckState.Unchecked;
            if (e.NewValue == CheckState.Checked) _ticked.Add(j); else _ticked.Remove(j);
        }

        // A touch anywhere on the row ticks it. On the box itself Windows already does.
        private void lvJobs_MouseClick(object sender, MouseEventArgs e)
        {
            var hit = lvJobs.HitTest(e.Location);
            if (hit.Item == null || hit.Location == ListViewHitTestLocations.StateImage) return;
            hit.Item.Checked = !hit.Item.Checked;
        }

        private void cboYear_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            _years.Take(cboYear);
            FillList();
        }

        private void btnAll_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvJobs.Items)
                if (((ImportJob)item.Tag).State != ImportState.NoData) item.Checked = true;
        }

        private void btnNone_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvJobs.Items) item.Checked = false;
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            // Only what is on the screen: jobs of a year that is not shown are left as they are.
            var shown    = lvJobs.Items.Cast<ListViewItem>().Select(i => (ImportJob)i.Tag).ToList();
            var accepted = shown.Where(j => _ticked.Contains(j)).ToList();
            var rejected = shown.Where(j => !_ticked.Contains(j) && j.State == ImportState.New).ToList();
            int replace  = accepted.Count(j => j.HereId > 0);

            if (accepted.Count == 0 && rejected.Count == 0)
            { Props.ShowMessage(Lang.lgImportNoneTicked, "", 3000, true); return; }

            string prompt = string.Format(Lang.lgImportPrompt, accepted.Count - replace, replace, rejected.Count);
            if (replace > 0) prompt += Environment.NewLine + Lang.lgImportReplaceWarning;
            if (JobSplitter.AnySplit(Core.Database, accepted.Where(j => j.HereId > 0).Select(j => j.HereId)))
                prompt += Environment.NewLine + Lang.lgSplitImportWarning;
            if (!frmMsgBox.Ask(this, prompt, Lang.lgTitleImportJobs)) return;

            if (Core.Collector.ActiveJobId > 0) return;     // recording needs the database
            Cursor = Cursors.WaitCursor;
            try
            {
                var (added, replaced) = _importer.Import(accepted, rejected);
                Imported |= added + replaced > 0;
                _importer.Refresh();
                StartOver();
                Props.ShowMessage(string.Format(Lang.lgImportDone, added, replaced));
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmMenuJobsImport/Import: " + ex.Message);
                Props.ShowMessage(Lang.lgImportFailed + " " + ex.Message, "", 5000, true);
            }
            finally { Cursor = Cursors.Default; }
        }

        private void btnImportClose_Click(object sender, EventArgs e) => this.Close();
    }
}
