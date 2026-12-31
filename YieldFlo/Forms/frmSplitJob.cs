using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GMap.NET;
using GMap.NET.WindowsForms;
using YieldFlo.Classes;
using YieldFlo.Database;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    /// <summary>Lists the parts of a finished job, to move some of them to a new job.</summary>
    public partial class frmSplitJob : Form
    {
        /// <summary>The job to select afterwards, or -1 when nothing changed.</summary>
        public int ResultJobId { get; private set; } = -1;

        private readonly int _jobId;
        private readonly int _parentId;
        private string _jobName = "";
        private int    _cropId, _fieldId;
        private double _testWeight;
        private List<YieldDataPoint> _points = new List<YieldDataPoint>();
        private List<JobPart> _parts = new List<JobPart>();
        private readonly List<int> _cropIds = new List<int>(), _fieldIds = new List<int>();
        private readonly List<List<GMapPolygon>> _drawn = new List<List<GMapPolygon>>();
        private readonly SolidBrush _stays = new SolidBrush(Color.FromArgb(170, 60, 150, 255));
        private readonly SolidBrush _moves = new SolidBrush(Color.FromArgb(210, 255, 150, 0));
        private readonly Pen _noLine = new Pen(Color.FromArgb(0, Color.Black));

        private bool  _dragging;
        private Point _dragStart;

        public frmSplitJob(int jobId)
        {
            _jobId    = jobId;
            _parentId = JobSplitter.ParentOf(Core.Database, jobId);
            InitializeComponent();
            Core.Tls.FitText(this);
        }

        private void frmSplitJob_Load(object sender, EventArgs e)
        {
            ApplyTheme();
            FormPositions.Restore(this);
            this.FormClosed += (s2, ev2) =>
            {
                FormPositions.Save(this);
                gmap.Overlays.Clear();
                _stays.Dispose(); _moves.Dispose(); _noLine.Dispose();
            };
            foreach (Control c in new Control[] { pnlTitle, lblTitle })
            {
                c.MouseDown += (s, ev) => { if (ev.Button == MouseButtons.Left) { _dragging = true; _dragStart = ev.Location; } };
                c.MouseMove += (s, ev) => { if (_dragging) { Left += ev.X - _dragStart.X; Top += ev.Y - _dragStart.Y; } };
                c.MouseUp   += (s, ev) => _dragging = false;
            }

            lvParts.Columns.Add(Lang.lgColDate, 142);       // includes the tick box
            lvParts.Columns.Add(Lang.lgColTime, 128);
            lvParts.Columns.Add(Props.AreaUnit,  66, HorizontalAlignment.Right);
            lvParts.Columns.Add(Props.MassUnit,  84, HorizontalAlignment.Right);
            lvParts.Columns.Add("",             106);
            lvParts.StateImageList = frmMenuJobsImport.TickBoxes(28);

            var job = Core.Database.Jobs.GetAll().First(j => j.id == _jobId);
            _jobName = job.name;
            _cropId = job.cropId;
            _fieldId = job.fieldId;
            _testWeight = Props.CropTestWeight(job.cropId);
            _points = Core.Database.YieldData.GetByJob(_jobId);
            _parts  = JobSplitter.Parts(_points, job.ha, job.kg);

            lblJob.Text = job.name + "  |  " + job.date;
            foreach (var p in _parts)
            {
                var item = new ListViewItem(p.From.ToString("yyyy-MM-dd")) { Tag = p };
                item.SubItems.Add($"{p.From:HH:mm} - {p.To:HH:mm}");
                item.SubItems.Add(Props.DisplayArea(p.Ha).ToString("N1"));
                item.SubItems.Add(Props.DisplayMass(p.Kg, _testWeight).ToString(Props.IsMetric ? "N1" : "N0"));
                item.SubItems.Add(p.Separate ? Lang.lgSplitSeparate : "");
                if (p == _parts[0]) item.ForeColor = Color.Silver;      // always stays
                lvParts.Items.Add(item);
            }

            txtName.Text = job.name + " 2";
            foreach (var f in Core.Database.Fields.GetAll()) { _fieldIds.Add(f.id); cboField.Items.Add(f.name); }
            cboField.SelectedIndex = _fieldIds.IndexOf(job.fieldId);
            foreach (var c in Core.Database.Crops.GetAll()) { _cropIds.Add(c.id); cboCrop.Items.Add(c.name); }
            cboCrop.SelectedIndex = _cropIds.IndexOf(job.cropId);
            KeyboardHelper.Wire(this, txtName, Lang.lgColJobName);

            btnJoin.Enabled = _parentId > 0;
            double widthM = 9.144;
            foreach (var h in Core.Database.Headers.GetAll()) if (h.id == job.headerId) widthM = h.widthM;
            Draw(widthM);
            ShowChoice();
        }

        private void ApplyTheme()
        {
            var back = Properties.Settings.Default.MainBackColour;
            var fore = Properties.Settings.Default.MainForeColour;
            var ctrl = Color.FromArgb(60, 60, 60);
            pnlTitle.BackColor   = back;
            pnlContent.BackColor = back;
            lblTitle.ForeColor   = Color.FromArgb(180, 200, 220);
            foreach (Control c in pnlContent.Controls)
            {
                if (c is Label) c.ForeColor = fore;
                else if (!(c is GMapControl)) { c.BackColor = ctrl; c.ForeColor = Color.White; }
            }
            btnSplit.BackColor = Color.FromArgb(0, 90, 0);
        }

        // ── The map ──────────────────────────────────────────────────────────

        private void Draw(double widthM)
        {
            frmYieldMap.SetUpMap(gmap);
            var overlay = new GMapOverlay("parts");
            foreach (var part in _parts)
            {
                var drawn = new List<GMapPolygon>();
                for (int i = part.First + 1; i <= part.Last; i++)
                {
                    var corners = frmYieldMap.Swath(_points[i - 1], _points[i], widthM);
                    if (corners == null) continue;
                    var poly = new GMapPolygon(corners, "p") { Fill = _stays, Stroke = _noLine };
                    drawn.Add(poly);
                    overlay.Polygons.Add(poly);
                }
                _drawn.Add(drawn);
            }
            gmap.Overlays.Add(overlay);
            if (_points.Count == 0) return;

            ShowAll();
        }

        // Everything, also a small part far away: that is what this window is for.
        private void ShowAll() => FitTo(_points, 0);

        // A small part far away is only a dot on the whole job, so the map goes to a touched part,
        // with enough around it to see which field it is in.
        private void ShowPart(JobPart part) => FitTo(_points.GetRange(part.First, part.Last - part.First + 1), 800);

        private void FitTo(List<YieldDataPoint> points, double leastMetres)
        {
            var cut = points.Where(p => p.YieldRate > 0).ToList();
            if (cut.Count == 0) cut = points;
            if (cut.Count == 0) return;
            double minLat = cut.Min(p => p.Latitude),  maxLat = cut.Max(p => p.Latitude);
            double minLon = cut.Min(p => p.Longitude), maxLon = cut.Max(p => p.Longitude);
            double lat = leastMetres / 111320, lon = lat / Math.Cos(minLat * Math.PI / 180);
            double addLat = Math.Max(0, lat - (maxLat - minLat)) / 2, addLon = Math.Max(0, lon - (maxLon - minLon)) / 2;
            frmYieldMap.Fit(gmap, minLat - addLat, maxLat + addLat, minLon - addLon, maxLon + addLon);
        }

        private void btnZoomAll_Click(object sender, EventArgs e) => ShowAll();
        private void btnZoomIn_Click(object sender, EventArgs e)  => gmap.Zoom = Math.Min(gmap.MaxZoom, gmap.Zoom + 0.5);
        private void btnZoomOut_Click(object sender, EventArgs e) => gmap.Zoom = Math.Max(gmap.MinZoom, gmap.Zoom - 0.5);

        // ── The parts ────────────────────────────────────────────────────────

        private List<JobPart> Ticked() =>
            lvParts.Items.Cast<ListViewItem>().Where(i => i.Checked).Select(i => (JobPart)i.Tag).ToList();

        private void lvParts_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (e.Index == 0) e.NewValue = CheckState.Unchecked;
        }

        private void lvParts_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (e.Item.Index < 0 || e.Item.Index >= _drawn.Count) return;
            foreach (var poly in _drawn[e.Item.Index]) poly.Fill = e.Item.Checked ? _moves : _stays;
            if (e.Item.Checked) ShowPart((JobPart)e.Item.Tag); else ShowAll();
            gmap.Refresh();
            ShowChoice();
        }

        // A touch anywhere on the row ticks it. On the box itself Windows already does.
        private void lvParts_MouseClick(object sender, MouseEventArgs e)
        {
            var hit = lvParts.HitTest(e.Location);
            if (hit.Item?.Index == 0) ShowPart((JobPart)hit.Item.Tag);     // always stays, so it can only be looked at
            if (hit.Item == null || hit.Location == ListViewHitTestLocations.StateImage) return;
            hit.Item.Checked = !hit.Item.Checked;
        }

        private static string AreaText(double ha) => Props.DisplayArea(ha).ToString("N1") + " " + Props.AreaUnit;

        private void ShowChoice()
        {
            var move = Ticked();
            btnSplit.Enabled = move.Count > 0;
            lblHint.Text = _parts.Count < 2 ? Lang.lgSplitOnePart
                : move.Count == 0 ? Lang.lgSplitHint
                : string.Format(Lang.lgSplitMoves, AreaText(move.Sum(p => p.Ha)));
        }

        // ── Buttons ──────────────────────────────────────────────────────────

        private void btnSplit_Click(object sender, EventArgs e)
        {
            var move = Ticked();
            string name = txtName.Text.Trim();
            if (move.Count == 0) return;
            if (name == "") { Props.ShowMessage(Lang.lgEnterJobName, "", 2000, true); return; }

            string prompt = string.Format(Lang.lgSplitPrompt, AreaText(move.Sum(p => p.Ha)), name);
            if (HasScale(_jobId)) prompt += Environment.NewLine + Lang.lgSplitScaleGone;
            if (!frmMsgBox.Ask(this, prompt, Lang.lgSplitJob)) return;

            int cropId  = cboCrop.SelectedIndex  >= 0 ? _cropIds[cboCrop.SelectedIndex]   : _cropId;
            int fieldId = cboField.SelectedIndex >= 0 ? _fieldIds[cboField.SelectedIndex] : _fieldId;
            if (!Try(() => ResultJobId = JobSplitter.Split(Core.Database, _jobId, _points, move, name, fieldId, cropId))) return;

            Props.WriteActivityLog($"Job {_jobId} split: {move.Sum(p => p.Ha):F2} ha to job {ResultJobId}");
            if (cropId != _cropId && frmMsgBox.Ask(this, string.Format(Lang.lgSplitRecalc, cboCrop.Text), Lang.lgSplitJob))
                Try(() => JobRecalc.Run(this, ResultJobId));
            this.Close();
        }

        private void btnJoin_Click(object sender, EventArgs e)
        {
            string parent = Core.Database.Jobs.GetAll().First(j => j.id == _parentId).name;
            if (_parentId == Core.Collector?.ActiveJobId) { Props.ShowMessage(Lang.lgSplitActive, "", 3000, true); return; }
            string prompt = string.Format(Lang.lgJoinPrompt, _jobName, parent);
            if (HasScale(_jobId) || HasScale(_parentId)) prompt += Environment.NewLine + Lang.lgSplitScaleGone;
            if (!frmMsgBox.Ask(this, prompt, Lang.lgJoinBack)) return;
            if (!Try(() => JobSplitter.Join(Core.Database, _jobId))) return;
            ResultJobId = _parentId;
            Props.WriteActivityLog($"Job {_jobId} joined back into {_parentId}");
            this.Close();
        }

        private static bool HasScale(int jobId) =>
            Core.Database.Jobs.GetScales().TryGetValue(jobId, out var s) && s.scaleKg > 0;

        private bool Try(Action work)
        {
            Cursor = Cursors.WaitCursor;
            try { work(); return true; }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmSplitJob: " + ex.Message);
                Props.ShowMessage(ex.Message, "", 5000, true);
                return false;
            }
            finally { Cursor = Cursors.Default; }
        }

        private void btnSplitClose_Click(object sender, EventArgs e) => this.Close();
    }
}
