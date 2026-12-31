using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms;
using YieldFlo.Classes;
using YieldFlo.Communication.Map;
using YieldFlo.Database;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    public partial class frmYieldMap : Form
    {
        private bool   _isMini = true;
        private double _savedFullZoom = 17;
        private double _headerWidthM  = 9.144;

        // Mini bar drag
        private bool  _miniDragging;
        private Point _miniDragStart;

        // Click-vs-drag detection on gmap in mini mode
        private Point _gmapClickStart;

        // GDI brushes/pens owned by the current swath overlay. Polygons share these;
        // they must be disposed on every full rebuild — leaking ~6000 handles per
        // rebuild exhausts the 10k GDI limit (coverage and legend go blank once
        // drawing starts failing).
        private readonly List<IDisposable> _overlayGdi = new List<IDisposable>();

        // Persistent swath overlay + incremental-draw state. The live timer must NOT
        // rebuild everything every 5 s (that erases the painted coverage for a frame
        // and rescales/redraws the legend). Instead we keep one overlay, freeze the
        // colour scale on the first build, and append only swaths for new points.
        private GMapOverlay _yieldOverlay;
        private int    _drawnRawCount;               // raw points already turned into swaths
        private double _scaleMin, _scaleMax, _scaleRange;
        private double _testWeight;     // the drawn job's crop, lb/bu
        private string _cropName = "";
        private bool   _scaleSet;
        private Dictionary<int, SolidBrush> _brushCache;  // shared across rebuild + append
        private Pen    _stroke;

        // Ribbon-break guards (match RateController YieldOverlayCreator). A segment is
        // drawn only where grain flows on both ends AND the two points are close in
        // space and time — otherwise the machine travelled that ground without grain
        // (flow stopped, headland turn, GPS jump) and it must stay blank.
        internal const double MaxBridgeMeters  = 5.0;
        internal const double MaxBridgeSeconds = 3.0;

        // Job list, with the groups of jobs in it (see JobGroup.ListId)
        private readonly List<int> _jobIds = new List<int>();
        private readonly Dictionary<int, JobGroup> _groups = new Dictionary<int, JobGroup>();

        // Live-update timer
        private System.Windows.Forms.Timer _liveTimer;

        // Heading-up rotation state
        private float _lastBearing;

        // Full map: stay on the combine, heading-up. The button's state is saved; dragging
        // the map or picking another job turns it off only until the full map next opens.
        private bool _follow;
        private bool Following => _isMini || _follow;

        // Suppresses cboJob_SelectedIndexChanged while the combo is being
        // rebuilt, so a list refresh can't recentre/rezoom the map.
        private bool _reloadingCombo;

        public frmYieldMap()
        {
            InitializeComponent();
            Core.Tls.FitText(this);
        }

        // ── Load ──────────────────────────────────────────────────────────────

        private void frmYieldMap_Load(object sender, EventArgs e)
        {
            InitMap();
            _reloadingCombo = true;
            LoadJobCombo();
            SelectCurrentJob();
            _reloadingCombo = false;
            SetMiniMode(true);
            LoadYieldData();
            YearFilter.Changed += YearFilter_Changed;
            this.FormClosed += (s, ev) => YearFilter.Changed -= YearFilter_Changed;
            Core.JobStateChanged += Core_JobStateChanged;
            this.FormClosed += (s, ev) => Core.JobStateChanged -= Core_JobStateChanged;

            // Mini map follows the vehicle (like RateController): re-centre on the
            // current GPS fix each update. Unsubscribed on close.
            Core.UpdateDisplay += Core_UpdateDisplay;
            gmap.Paint += Gmap_Paint;
            this.FormClosed += (s, ev) => Core.UpdateDisplay -= Core_UpdateDisplay;

            _liveTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _liveTimer.Tick += LiveTimer_Tick;
            _liveTimer.Start();
            this.FormClosed += (s, ev) => _liveTimer.Stop();
        }

        private void Core_JobStateChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke((Action)(() =>
            {
                // JobStateChanged also fires on every auto-pause/resume (grain
                // flow stopping/starting). Rebuild the list with the selection
                // event suppressed and recentre/rezoom ONLY when the job the
                // map shows actually changed — never over a flow stop, which
                // used to reset the operator's zoom.
                _reloadingCombo = true;
                LoadJobCombo();
                SelectCurrentJob();
                _reloadingCombo = false;
                int idx = cboJob.SelectedIndex;
                bool jobChanged = idx >= 0 && idx < _jobIds.Count && _jobIds[idx] != _drawnJobId;
                LoadYieldData(center: jobChanged);
            }));
        }

        // Keep the mini map centred on the vehicle. Fires on the UI thread with each
        // display update (same event frmMain uses to refresh gauges). Full mode is
        // left free so the operator can pan/zoom the whole field, unless Follow is on.
        // Only Position is set — the current zoom is preserved.
        private void Core_UpdateDisplay(object sender, EventArgs e)
        {
            if (!Following || this.IsDisposed || !this.IsHandleCreated) return;
            if (!_isMini && gmap.IsDragging) return;    // the drag is about to turn Follow off
            gmap.Invalidate();      // so the arrow goes away when the GPS does
            var gps = Core.GPS;
            if (gps == null || !gps.IsConnected) return;
            if (gps.Latitude == 0 && gps.Longitude == 0) return;
            gmap.Position = new PointLatLng(gps.Latitude, gps.Longitude);

            // Heading-up (like AOG): rotate the map so the direction of
            // travel points up. Rate-limited to >5° changes so tile redraws
            // don't fire on every GPS tick; GPS heading is noise when parked,
            // so below walking speed the last rotation is held.
            if (gps.Speed > 0.5f)
            {
                float hdg = gps.Heading;
                float diff = Math.Abs(((hdg - _lastBearing + 540f) % 360f) - 180f);
                if (diff > 5f)
                {
                    _lastBearing = hdg;
                    gmap.Bearing = hdg;
                }
            }
        }

        // The combine, while the map follows it. The yield strip starts one processing delay
        // behind it, so zoomed in the strip can be off the map and only this shows
        // that the map is following.
        private void Gmap_Paint(object sender, PaintEventArgs e)
        {
            var gps = Core.GPS;
            if (!Following || gps == null || !gps.IsConnected) return;
            if (gps.Latitude == 0 && gps.Longitude == 0) return;

            GPoint p = gmap.FromLatLngToLocal(new PointLatLng(gps.Latitude, gps.Longitude));
            var state = e.Graphics.Save();
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.TranslateTransform(p.X, p.Y);
            if (gps.Speed > 0.5f) e.Graphics.RotateTransform(gps.Heading - _lastBearing);
            var arrow = new[] { new Point(0, -13), new Point(9, 11), new Point(0, 6), new Point(-9, 11) };
            e.Graphics.FillPolygon(Brushes.White, arrow);
            using (var outline = new Pen(Color.Black, 2f)) e.Graphics.DrawPolygon(outline, arrow);
            e.Graphics.Restore(state);
        }

        private void LiveTimer_Tick(object sender, EventArgs e)
        {
            if (Core.Collector == null || !Core.Collector.IsRecording) return;
            int idx = cboJob.SelectedIndex;
            if (idx < 0 || idx >= _jobIds.Count) return;
            if (_jobIds[idx] != Core.Collector.ActiveJobId) return;
            LoadYieldData(center: false);
        }

        // ── GMap init ─────────────────────────────────────────────────────────

        private void InitMap()
        {
            SetUpMap(gmap);
            gmap.MouseWheel += Gmap_MouseWheel;
        }

        internal static void SetUpMap(GMapControl gmap)
        {
            string cacheDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "YieldFlo", "MapCache");
            Directory.CreateDirectory(cacheDir);

            GMaps.Instance.Mode  = AccessMode.ServerAndCache;
            gmap.CacheLocation   = cacheDir;
            gmap.MapProvider     = ArcGIS_World_Imagery_Provider.Instance;
            gmap.MinZoom         = 1;
            gmap.MaxZoom         = 20;
            gmap.Zoom            = 16;
            gmap.ShowCenter      = false;
            gmap.ScaleMode       = ScaleModes.Fractional;    // see Fit
            gmap.MouseWheelZoomEnabled = false;             // whole steps only
            gmap.PolygonsEnabled = true;
            gmap.MarkersEnabled  = false;
            gmap.RoutesEnabled   = false;
            gmap.DragButton      = MouseButtons.Left;
            gmap.Position        = new PointLatLng(52.0, -106.0);  // default: prairies
        }

        // ── Mini / full mode ──────────────────────────────────────────────────

        private void btnFollow_Click(object sender, EventArgs e)
        {
            SetFollow(!_follow);
            Properties.Settings.Default.MapFollow = _follow;
            Properties.Settings.Default.Save();
        }

        // The active job, or the newest when none is.
        private bool ShowingCurrentJob()
        {
            int active = Core.Collector?.ActiveJobId ?? -1;
            int idx = cboJob.SelectedIndex;
            return idx >= 0 && idx < _jobIds.Count && _jobIds[idx] == (active > 0 ? active : _newestId);
        }

        // Turning it off goes back to north-up, at the same place and zoom.
        private void SetFollow(bool on)
        {
            _follow = on;
            btnFollow.BackColor = on ? Color.FromArgb(0, 110, 0) : btnZoomInFull.BackColor;
            if (on)
            {
                gmap.Zoom = Math.Floor(gmap.Zoom);      // whole steps while the map turns
                Core_UpdateDisplay(this, EventArgs.Empty);
            }
            else if (!_isMini)
            {
                gmap.Bearing = 0;
                _lastBearing = 0;
                gmap.Invalidate();
            }
        }

        private void SetMiniMode(bool mini)
        {
            if (_isMini != mini)
            {
                _isMini = mini;
                ReloadJobCombo(SelectedJobId);      // the year only counts on the full map
            }
            SetFollow(false);
            pnlToolbar.Visible = !mini;
            pnlMiniBar.Visible = mini;
            this.TopMost       = true;

            if (mini)
            {
                this.FormBorderStyle = FormBorderStyle.None;
                this.Size            = new Size(300, 314);
                gmap.CanDragMap      = true;
                gmap.DragButton      = MouseButtons.Left;
                gmap.Bounds          = new Rectangle(0, 44, 300, 270);
                pnlMiniBar.Bounds    = new Rectangle(0, 0, 300, 44);
                FormPositions.Restore(this);
                ShowLegend();
            }
            else
            {
                var wa = Screen.GetWorkingArea(this);
                this.FormBorderStyle = FormBorderStyle.None;
                this.Bounds          = wa;
                gmap.CanDragMap      = true;
                gmap.DragButton      = MouseButtons.Left;

                int toolH   = pnlToolbar.Height;
                pnlToolbar.Bounds = new Rectangle(0, 0, wa.Width, toolH);
                gmap.Bounds       = new Rectangle(0, toolH, wa.Width, wa.Height - toolH);

                gmap.Zoom = _savedFullZoom;

                // Anchor buttons to right edge of toolbar
                btnClose.Location       = new Point(wa.Width - 108, 6);
                btnZoomInFull.Location  = new Point(wa.Width - 158, 6);
                btnZoomOutFull.Location = new Point(wa.Width - 208, 6);
                btnPrint.Location       = new Point(wa.Width - 314, 6);
                btnRecalc.Location      = new Point(wa.Width - 530, 6);
                btnFollow.Location      = new Point(wa.Width - 580, 6);
                LayoutJobCombos();

                // gmap is first in the Controls collection (= top of z-order);
                // make sure the toolbar paints above it.
                pnlToolbar.BringToFront();
                ShowLegend();

                SetFollow(Properties.Settings.Default.MapFollow && ShowingCurrentJob());
            }
        }

        // ── Mini bar drag ─────────────────────────────────────────────────────

        private void pnlMiniBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _miniDragging = true; _miniDragStart = e.Location; }
        }

        private void pnlMiniBar_MouseMove(object sender, MouseEventArgs e)
        {
            if (_miniDragging) { Left += e.X - _miniDragStart.X; Top += e.Y - _miniDragStart.Y; }
        }

        private void pnlMiniBar_MouseUp(object sender, MouseEventArgs e)
        {
            _miniDragging = false;
        }

        // ── GMap mouse — click to expand ──────────────────────────────────────

        private void Gmap_MouseDown(object sender, MouseEventArgs e)
        {
            _gmapClickStart = e.Location;
        }

        private void Gmap_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int dx = Math.Abs(e.Location.X - _gmapClickStart.X);
            int dy = Math.Abs(e.Location.Y - _gmapClickStart.Y);
            if (dx >= 6 || dy >= 6)
            {
                if (_follow) SetFollow(false);      // dragged away from the combine
                return;
            }

            if (_isMini)
            {
                FormPositions.Save(this);
                _savedFullZoom = gmap.Zoom;
                SetMiniMode(false);
                // Showing the whole field would take a following map off the combine.
                LoadYieldData(center: !(_follow && Core.GPS.IsConnected));
            }
            else
            {
                _savedFullZoom = gmap.Zoom;
                SetMiniMode(true);
                LoadYieldData();
            }
        }

        // ── Job combo ────────────────────────────────────────────────────────

        private readonly List<string> _jobNames = new List<string>();
        private readonly YearFilter _years = new YearFilter(shared: true);
        // The small map has no year list, and has to show the job being recorded.
        private bool Shows(string date) => _isMini || _years.Shows(date);
        private ColumnList _jobColumns;
        private int _newestId = -1;         // the newest job
        private int _newestShownId = -1;    // and the newest in the list

        private void LoadJobCombo()
        {
            _jobIds.Clear();
            _jobNames.Clear();
            var rows = new List<string[]>();
            string newestDate = "", newestShown = "";
            _newestId = _newestShownId = -1;

            var jobs = Core.Database.Jobs.GetAll();
            jobs.Sort((a, b) =>
            {
                int c = string.CompareOrdinal(a.date, b.date);      // oldest first, then name
                if (c == 0) c = string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase);
                return c != 0 ? c : a.id.CompareTo(b.id);
            });

            // The job being recorded has to be in the list.
            int active = Core.Collector?.ActiveJobId ?? -1;
            string activeDate = null;
            foreach (var j in jobs) if (j.id == active) activeDate = j.date;
            _years.Fill(cboYear, jobs.ConvertAll(j => j.date), activeDate);

            _groups.Clear();
            var groups = JobGroups.GetAll(Core.Database);
            void AddGroups(string before)       // after the jobs of the same day
            {
                while (groups.Count > 0 && (before == null || string.CompareOrdinal(groups[0].Date, before) < 0))
                {
                    var g = groups[0];
                    groups.RemoveAt(0);
                    if (!Shows(g.Date)) continue;
                    rows.Add(new[] { g.Name, g.Date, string.Format(Lang.lgGroupCount, g.Jobs.Count) });
                    _jobIds.Add(g.ListId);
                    _jobNames.Add(g.Name);
                    _groups[g.ListId] = g;
                }
            }

            foreach (var j in jobs)
            {
                AddGroups(j.date);
                int c = string.CompareOrdinal(j.date, newestDate);
                bool newest = c > 0 || (c == 0 && j.id > _newestId);
                if (newest) { newestDate = j.date; _newestId = j.id; }
                if (!Shows(j.date)) continue;
                rows.Add(new[] { j.name, j.date, j.combine });
                _jobIds.Add(j.id);
                _jobNames.Add(j.name);
                c = string.CompareOrdinal(j.date, newestShown);
                if (c > 0 || (c == 0 && j.id > _newestShownId)) { newestShown = j.date; _newestShownId = j.id; }
            }
            AddGroups(null);
            if (_jobColumns == null) _jobColumns = new ColumnList(cboJob);
            _jobColumns.SetRows(rows);
            LayoutJobCombos();
        }

        // The year list only shows when there is more than one year.
        private void LayoutJobCombos()
        {
            int left = _years.HasChoice ? 118 : 8;
            int full = (_jobColumns?.FullWidth ?? 0) + SystemInformation.VerticalScrollBarWidth + 8;
            int right = System.Math.Max(388, System.Math.Min(btnFollow.Left - 12, left + full));
            cboYear.Visible = _years.HasChoice;
            cboYear.Bounds  = new Rectangle(8, 6, 104, 36);
            cboJob.Bounds   = new Rectangle(left, 6, right - left, 36);
            cboJob.DropDownWidth = System.Math.Max(cboJob.Width, full);
        }

        private void cboYear_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_reloadingCombo) _years.Take(cboYear);
        }

        // Chosen here or on another page.
        private void YearFilter_Changed()
        {
            if (_isMini || !IsHandleCreated || IsDisposed) return;
            BeginInvoke((Action)ShowYear);
        }

        private void ShowYear()
        {
            if (_isMini) return;
            ReloadJobCombo(-1);
            if (_follow) SetFollow(false);
            LoadYieldData();
        }

        // Selects keepId when it is in the list, else the current job.
        private void ReloadJobCombo(int keepId)
        {
            _reloadingCombo = true;
            LoadJobCombo();
            SelectCurrentJob(keepId);
            _reloadingCombo = false;
        }

        private int SelectedJobId =>
            cboJob.SelectedIndex >= 0 && cboJob.SelectedIndex < _jobIds.Count ? _jobIds[cboJob.SelectedIndex] : -1;

        private void SelectCurrentJob(int keepId = -1)
        {
            int idx = _jobIds.IndexOf(keepId);
            if (idx < 0) idx = _jobIds.IndexOf(Core.Collector?.ActiveJobId ?? -1);
            if (idx < 0) idx = _jobIds.IndexOf(_newestShownId);
            cboJob.SelectedIndex = idx >= 0 ? idx : (_jobIds.Count > 0 ? 0 : -1);

            int sel = cboJob.SelectedIndex;
            lblMiniJob.Text = (sel >= 0 && sel < _jobNames.Count)
                ? _jobNames[sel]
                : Lang.lgNoJobs;
        }

        private void cboJob_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_reloadingCombo) return;
            if (_follow) SetFollow(false);          // looking at another job
            LoadYieldData();
        }

        // ── Yield overlay ─────────────────────────────────────────────────────

        // Job whose data is currently drawn — lets a transient failure (locked DB
        // read, combo mid-reload) keep the existing drawing instead of wiping it.
        private int _drawnJobId = -1;

        // Completed passes in the data as drawn. A pass ending rewrites the cells at
        // its tail (see PassTransients), and those are cells already on screen — so
        // appending the new ones is not enough, the overlay has to be rebuilt.
        private int _drawnPassCount = -1;

        private void ClearSwathOverlay()
        {
            gmap.Overlays.Clear();
            foreach (var d in _overlayGdi) d.Dispose();
            _overlayGdi.Clear();
            _yieldOverlay  = null;
            _brushCache    = null;
            _stroke        = null;
            _scaleSet      = false;
            _drawnRawCount = 0;
            ShowLegend();
        }

        private void LoadYieldData(bool center = true)
        {
            int idx = cboJob.SelectedIndex;
            if (idx < 0 || idx >= _jobIds.Count) return;   // combo mid-reload — keep current drawing

            int jobId = _jobIds[idx];
            btnRecalc.Enabled = !JobGroup.IsGroup(jobId);       // one job at a time
            if (_groups.TryGetValue(jobId, out var group)) { DrawGroup(group, center); return; }

            List<YieldDataPoint> points;
            // Keep the current drawing on a transient read failure, but log it.
            // A bare silent catch here hid a hard schema mismatch for as long as it
            // existed: every job read threw, every map drew blank, and nothing was
            // written anywhere to say so.
            try   { points = Core.Database.YieldData.GetByJob(jobId); }
            catch (Exception ex) { Props.WriteErrorLog("frmYieldMap/LoadYieldData: " + ex.Message); return; }

            if (points.Count == 0)
            {
                // A different job with no data must show empty; the SAME job
                // suddenly reading empty is transient — don't wipe the map.
                if (jobId != _drawnJobId) { ClearSwathOverlay(); _drawnJobId = jobId; }
                return;
            }

            // The ends of a pass are not measurements of the ground under them —
            // the machine is still filling on the way in and still emptying on the
            // way out. Repaint them from the crop beside them before anything reads
            // a yield off this list, so the colour scale is set from honest values too.
            int completedPasses = PassTransients.Apply(points);

            // Live update of the same job: if only new points arrived and they all
            // fall within the frozen colour scale, append their swaths to the
            // existing overlay instead of rebuilding. This is what stops the coverage
            // flashing away and the legend being redrawn on every 5 s tick.
            bool sameJob = jobId == _drawnJobId && _yieldOverlay != null && _scaleSet
                           && completedPasses == _drawnPassCount;
            if (sameJob && points.Count >= _drawnRawCount)
            {
                // The scale is percentile-based, so the odd point beyond it is
                // EXPECTED (slow-down spikes clamp to the end colours). Only a
                // run of out-of-scale points — the crop genuinely outgrew the
                // frozen scale — justifies a full rebuild.
                int outOfScale = 0;
                for (int i = _drawnRawCount; i < points.Count; i++)
                {
                    double y = points[i].YieldRate;
                    if (y > 0 && (y < _scaleMin || y > _scaleMax)) outOfScale++;
                }
                if (outOfScale <= 3)
                {
                    // Bridge each new point to its predecessor so coverage stays
                    // continuous (start at 1 so points[i-1] is valid; _drawnRawCount
                    // is the first unbridged point, whose predecessor is already drawn).
                    for (int i = Math.Max(1, _drawnRawCount); i < points.Count; i++)
                        AddSwath(_yieldOverlay, points[i - 1], points[i], _headerWidthM);
                    _drawnRawCount = points.Count;
                    // gmap.Refresh() — a plain Invalidate leaves the tile-cached
                    // control unpainted, so appended swaths never show (matches the
                    // RateControl GMap usage).
                    gmap.Refresh();
                    if (center) CenterOnData(points);
                    return;
                }
            }

            // Full (re)build: new job, or new data pushed past the frozen scale so
            // every swath's colour must be recomputed.
            RebuildSwaths(points, jobId, center);
        }

        // All the jobs of a group, on one colour scale. Where two cut the same ground, the later
        // one is on top.
        private void DrawGroup(JobGroup group, bool center)
        {
            var widths = new Dictionary<int, double>();
            foreach (var h in Core.Database.Headers.GetAll()) widths[h.id] = h.widthM;

            var all = new List<YieldDataPoint>();
            var strips = new List<(YieldDataPoint a, YieldDataPoint b, double widthM)>();
            try
            {
                foreach (var j in group.Jobs)
                {
                    var points = Core.Database.YieldData.GetByJob(j.Id);
                    PassTransients.Apply(points);
                    double w = widths.TryGetValue(j.HeaderId, out double x) ? x : 9.144;
                    for (int i = 1; i < points.Count; i++) strips.Add((points[i - 1], points[i], w));
                    all.AddRange(points);
                }
            }
            catch (Exception ex) { Props.WriteErrorLog("frmYieldMap/DrawGroup: " + ex.Message); return; }
            strips.Sort((p, q) => p.b.Timestamp.CompareTo(q.b.Timestamp));
            RebuildSwaths(all, group.Jobs[0].Id, center, strips);
            _drawnJobId = group.ListId;
        }

        // strips: for a group, the pairs of points to draw, with their header width.
        private void RebuildSwaths(List<YieldDataPoint> points, int jobId, bool center,
            List<(YieldDataPoint a, YieldDataPoint b, double widthM)> strips = null)
        {
            // Also applied here, not only in LoadYieldData: btnRecalc_Click passes a
            // freshly read list straight in. Idempotent, so the double call on the
            // LoadYieldData path costs one pass over the list and nothing else.
            if (strips == null) _drawnPassCount = PassTransients.Apply(points);

            // Header width can change between jobs; resolve it on a full rebuild only.
            _headerWidthM = 9.144;
            _testWeight   = 0;
            _cropName     = "";
            foreach (var j in Core.Database.Jobs.GetAll())
            {
                if (j.id != jobId) continue;
                _testWeight = Props.CropTestWeight(j.cropId);
                foreach (var c in Core.Database.Crops.GetAll())
                    if (c.id == j.cropId) { _cropName = c.name; break; }
                if (j.headerId > 0)
                {
                    foreach (var h in Core.Database.Headers.GetAll())
                        if (h.id == j.headerId) { _headerWidthM = h.widthM; break; }
                }
                break;
            }

            // Colour scale = 2nd..98th percentile of positive yields, frozen until
            // the next rebuild (RateController's TryComputeScale rule). Plain
            // min..max let a single slow-down spike (yield ∝ 1/speed with grain
            // still flowing) own the whole legend and squash the real crop into
            // one colour band; percentile ends clamp such outliers instead.
            double minY = double.MaxValue, maxY = double.MinValue;
            var vals = new List<double>();
            foreach (var pt in points)
            {
                double y = pt.YieldRate;
                if (y > 0 && !double.IsNaN(y) && !double.IsInfinity(y)) vals.Add(y);
            }
            if (vals.Count > 0)
            {
                vals.Sort();
                if (vals.Count < 10)
                {
                    minY = vals[0];
                    maxY = vals[vals.Count - 1];
                }
                else
                {
                    minY = vals[(int)Math.Floor(0.02 * (vals.Count - 1))];
                    maxY = vals[(int)Math.Ceiling(0.98 * (vals.Count - 1))];
                    if (maxY <= minY) { minY = vals[0]; maxY = vals[vals.Count - 1]; }
                }

                // One yield everywhere: put it in the middle band (RateController's rule).
                if (maxY - minY < 0.01)
                {
                    double pad = Math.Max(0.05 * maxY, 1.0);
                    minY = Math.Max(0, maxY - pad);
                    maxY += pad;
                }
            }

            var newOverlay = new GMapOverlay("yield");
            var oldGdi     = new List<IDisposable>(_overlayGdi);
            _overlayGdi.Clear();

            if (minY > maxY)
            {
                // No positive yields yet — show an empty overlay, no scale/legend.
                _scaleSet = false;
                ShowLegend();
            }
            else
            {
                _scaleMin   = minY;
                _scaleMax   = maxY;
                _scaleRange = maxY - minY;
                _scaleSet   = true;

                ShowLegend();

                _brushCache = new Dictionary<int, SolidBrush>();
                _stroke     = new Pen(Color.FromArgb(0, Color.Black));
                _overlayGdi.Add(_stroke);

                // Bridge every consecutive pair; AddSwath itself breaks the ribbon
                // across no-yield stretches and space/time gaps (no thinning — that
                // would inflate the gap between drawn points past the break guards).
                if (strips != null)
                    foreach (var s in strips) AddSwath(newOverlay, s.a, s.b, s.widthM);
                else
                for (int i = 1; i < points.Count; i++)
                    AddSwath(newOverlay, points[i - 1], points[i], _headerWidthM);
            }

            gmap.Overlays.Clear();
            gmap.Overlays.Add(newOverlay);
            _yieldOverlay  = newOverlay;
            _drawnJobId    = jobId;
            _drawnRawCount = points.Count;

            foreach (var d in oldGdi) d.Dispose();   // old polygons no longer referenced

            gmap.Refresh();
            NudgeRepaint();
            if (center) CenterOnData(points);
        }

        // GMap.NET 1.7.5 quirk: swapping Overlays' *content* (Clear + Add a new
        // GMapOverlay) while Position/Zoom/Size all stay unchanged does not
        // actually repaint — gmap.Refresh() alone leaves the old polygons on
        // screen (confirmed: btnRecalc_Click's rebuild never visibly updates
        // until something resizes gmap, e.g. toggling mini/full mode via
        // SetMiniMode's gmap.Bounds reassignment). A real Bounds change is what
        // forces GMap.NET to redraw, so replicate that here with an invisible
        // 1px nudge instead of relying on the caller to happen to resize/recenter.
        private void NudgeRepaint()
        {
            var b = gmap.Bounds;
            gmap.Bounds = new Rectangle(b.X, b.Y, Math.Max(1, b.Width - 1), b.Height);
            gmap.Bounds = b;
        }

        // Adds one swath as a ribbon quad spanning from point a to point b, coloured
        // by b's yield. Drawing a segment BETWEEN consecutive points (instead of a
        // fixed-length rectangle centred on one point) guarantees continuous coverage
        // regardless of speed or GPS-point spacing — the old approach guessed the
        // length from speed×time and left gaps whenever the guess fell short.
        // The ground between two points, or null when it is not to be drawn.
        internal static List<PointLatLng> Swath(YieldDataPoint a, YieldDataPoint b, double headerWidthM)
        {
            // Both ends must carry grain — a ribbon must never bridge FROM a no-yield
            // point (the ground travelled empty stays blank).
            if (a.YieldRate <= 0 || b.YieldRate <= 0 || b.Speed < 0.5) return null;

            // Break across a time gap (stop / headland turn / auto-pause resume).
            double dt = (b.Timestamp - a.Timestamp).TotalSeconds;
            if (dt <= 0 || dt > MaxBridgeSeconds) return null;

            // Null when the points coincide or the gap is too large.
            return ComputeSegmentCorners(
                a.Latitude, a.Longitude, b.Latitude, b.Longitude, a.Heading, b.Heading, headerWidthM, MaxBridgeMeters);
        }

        private void AddSwath(GMapOverlay overlay, YieldDataPoint a, YieldDataPoint b, double widthM)
        {
            if (!_scaleSet) return;
            var corners = Swath(a, b, widthM);
            if (corners == null) return;

            int band = YieldBand(b.YieldRate);
            if (!_brushCache.TryGetValue(band, out SolidBrush fill))
            {
                fill = new SolidBrush(Color.FromArgb(210, BandColors[band]));
                _brushCache[band] = fill;
                _overlayGdi.Add(fill);
            }

            overlay.Polygons.Add(new GMapPolygon(corners, "s") { Fill = fill, Stroke = _stroke });
        }

        // Shows the legend for the frozen scale, top right on the full-screen map. Redrawn
        // only on a full rebuild, so it does not flicker or rescale on every live tick.
        // Same look as RateController's yield legend.
        private void ShowLegend()
        {
            bool show = !_isMini && _scaleSet;
            picLegend.Visible = show;
            if (!show) return;

            var old = picLegend.Image;
            picLegend.Image = DrawLegend();
            old?.Dispose();
            picLegend.Location = new Point(gmap.Width - picLegend.Width - 10, 10);
        }

        private Bitmap DrawLegend()
        {
            const int margin = 10, swatch = 20, gap = 10, dashGap = 6, itemHeight = 25, titlePad = 8;

            // Enough decimals that no two bands read the same; t/ha always has one.
            double step = Props.DisplayRate(_scaleRange, _testWeight) / BandColors.Length;
            string format = step >= 1 && !Props.IsMetric ? "F0" : step >= 0.1 ? "F1" : "F2";
            string title = $"{(string.IsNullOrWhiteSpace(_cropName) ? Lang.lgYield : _cropName)} ({Props.RateUnit})";

            // The end bands are open: everything below, everything above.
            var lo = new string[BandColors.Length];
            var hi = new string[BandColors.Length];
            for (int i = 0; i < BandColors.Length; i++)
            {
                lo[i] = i == 0 ? "0" : BandEdge(i).ToString(format);
                hi[i] = i == BandColors.Length - 1 ? "" : BandEdge(i + 1).ToString(format);
            }

            using (var font = new Font("Microsoft Sans Serif", 14f))
            using (var titleFont = new Font(font, FontStyle.Underline))
            {
                float loWidth = 0, hiWidth = 0, dashWidth;
                SizeF titleSize;
                using (var tmp = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(tmp))
                {
                    titleSize = g.MeasureString(title, titleFont);
                    dashWidth = g.MeasureString("-", font).Width;
                    foreach (string s in lo) loWidth = Math.Max(loWidth, g.MeasureString(s, font).Width);
                    foreach (string s in hi) hiWidth = Math.Max(hiWidth, g.MeasureString(s, font).Width);
                }

                int content = swatch + gap + (int)Math.Ceiling(loWidth + dashGap + dashWidth + dashGap + hiWidth);
                int width   = Math.Max(120, Math.Max((int)Math.Ceiling(titleSize.Width), margin + content + margin));
                int top     = margin + (int)Math.Ceiling(titleSize.Height) + titlePad;
                var bmp     = new Bitmap(width, top + BandColors.Length * itemHeight + margin);

                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Black);
                    g.DrawString(title, titleFont, Brushes.White, (width - titleSize.Width) / 2f, margin);

                    int left = Math.Max(margin, (width - content) / 2);
                    for (int i = 0; i < BandColors.Length; i++)
                    {
                        int y = top + i * itemHeight;
                        var box = new Rectangle(left, y + (itemHeight - swatch) / 2, swatch, swatch);
                        using (var brush = new SolidBrush(BandColors[i])) g.FillRectangle(brush, box);
                        g.DrawRectangle(Pens.White, box);

                        float textX = left + swatch + gap;
                        float dashX = textX + loWidth + dashGap;
                        float textY = y + (itemHeight - g.MeasureString("0", font).Height) / 2f;
                        g.DrawString(lo[i], font, Brushes.White, textX, textY);
                        g.DrawString("-", font, Brushes.White, dashX, textY);
                        g.DrawString(hi[i], font, Brushes.White,
                            dashX + dashWidth + dashGap + hiWidth - g.MeasureString(hi[i], font).Width, textY);
                    }
                }
                return bmp;
            }
        }

        // The lower edge of a band, in the units shown.
        private double BandEdge(int band) =>
            Props.DisplayRate(_scaleMin + _scaleRange * band / BandColors.Length, _testWeight);

        // Builds a header-width ribbon quad from point 1 to point 2. The two long
        // edges are offset perpendicular to the travel direction by half the header
        // width, so consecutive segments share an edge and tile without gaps on
        // straight runs. Returns null if the points coincide (no direction).
        internal static List<PointLatLng> ComputeSegmentCorners(
            double lat1, double lon1, double lat2, double lon2,
            double heading1, double heading2, double widthM, double maxLenM)
        {
            double midLat  = (lat1 + lat2) / 2.0;
            double mPerLat = 111320.0;
            double mPerLon = Math.Max(1.0, 111320.0 * Math.Cos(midLat * Math.PI / 180.0));

            double dEast  = (lon2 - lon1) * mPerLon;
            double dNorth = (lat2 - lat1) * mPerLat;
            double len    = Math.Sqrt(dEast * dEast + dNorth * dNorth);
            if (len < 0.05 || len > maxLenM) return null;   // no movement, or gap too large to bridge

            // Direction from the GPS-reported heading (circular mean of the two
            // endpoints), not from the raw position delta: at typical 1 Hz point
            // spacing and harvest speed, consecutive fixes are only ~1m apart, and
            // ordinary GPS position noise is a large fraction of that — differencing
            // position swung the computed bearing by up to ~175° between segments
            // (verified against a real job log), producing a herringbone/zigzag
            // ribbon on a dead-straight pass. AOG's own heading stayed within ~1-2°
            // step to step on the same data.
            double h1 = heading1 * Math.PI / 180.0;
            double h2 = heading2 * Math.PI / 180.0;
            double sinAvg = (Math.Sin(h1) + Math.Sin(h2)) / 2.0;
            double cosAvg = (Math.Cos(h1) + Math.Cos(h2)) / 2.0;
            double mag = Math.Sqrt(sinAvg * sinAvg + cosAvg * cosAvg);
            double uE, uN;
            if (mag > 1e-6) { uE = sinAvg / mag; uN = cosAvg / mag; }
            else { uE = dEast / len; uN = dNorth / len; }   // headings ~180° apart — fall back to position delta

            // Unit perpendicular (travel direction rotated 90°), scaled to half width.
            double hW    = widthM / 2.0;
            double pLat  = uE * hW / mPerLat;
            double pLon  = -uN * hW / mPerLon;

            return new List<PointLatLng>
            {
                new PointLatLng(lat1 + pLat, lon1 + pLon),
                new PointLatLng(lat2 + pLat, lon2 + pLon),
                new PointLatLng(lat2 - pLat, lon2 - pLon),
                new PointLatLng(lat1 - pLat, lon1 - pLon),
            };
        }

        // Five solid bands, lowest yield first, red to blue so that red-green colour-blind users can tell them apart. The same colours as
        // RateController's yield map and its auto zones (Palette.YieldColors), so they agree.
        private static readonly Color[] BandColors =
        {
            Color.FromArgb(215,  25,  28),  // Red
            Color.FromArgb(253, 174,  97),  // Light orange
            Color.FromArgb(255, 255, 191),  // Pale yellow
            Color.FromArgb(171, 217, 233),  // Light blue
            Color.FromArgb( 44, 123, 182),  // Blue
        };

        private int YieldBand(double yield)
        {
            int band = (int)((yield - _scaleMin) / _scaleRange * BandColors.Length);
            return Math.Max(0, Math.Min(BandColors.Length - 1, band));
        }

        private void CenterOnData(List<YieldDataPoint> points)
        {
            if (points.Count == 0) return;
            // Without a stray patch far away: up to 1% of the points at each end, when they
            // more than double the size.
            var lat = points.ConvertAll(p => p.Latitude);  lat.Sort();
            var lon = points.ConvertAll(p => p.Longitude); lon.Sort();
            int last = points.Count - 1, cut = points.Count / 100;
            bool Stray(List<double> v) => v[last] - v[0] > 2.0 * (v[last - cut] - v[cut]) + 0.0005;
            if (!Stray(lat) && !Stray(lon)) cut = 0;
            double minLat = lat[cut], maxLat = lat[last - cut];
            double minLon = lon[cut], maxLon = lon[last - cut];

            Fit(gmap, minLat, maxLat, minLon, maxLon);
            // Following the combine turns the map, and keeps to whole steps.
            if (_isMini || _follow) gmap.Zoom = Math.Floor(gmap.Zoom);
        }

        // Not in whole steps: one doubles the size, so rounding down can leave a field half the
        // size of the screen. ZoomAndCenterMarkers only works for marker overlays.
        internal static void Fit(GMapControl gmap, double minLat, double maxLat, double minLon, double maxLon)
        {
            gmap.Position = new PointLatLng((minLat + maxLat) / 2.0, (minLon + maxLon) / 2.0);

            double dLon = Math.Max(0.0005, (maxLon - minLon) * 1.1);
            double dLat = Math.Max(0.0005, (maxLat - minLat) * 1.1);
            int w = gmap.Width  > 0 ? gmap.Width  : 300;
            int h = gmap.Height > 0 ? gmap.Height : 270;
            // Map tiles stretch north-south by 1/cos(latitude).
            double cosLat = Math.Cos((minLat + maxLat) / 2.0 * Math.PI / 180.0);
            double zLon = Math.Log(360.0 * w / (256.0 * dLon), 2);
            double zLat = Math.Log(360.0 * cosLat * h / (256.0 * dLat), 2);
            gmap.Zoom = Math.Max(gmap.MinZoom, Math.Min(gmap.MaxZoom, Math.Min(zLon, zLat)));
        }


        // ── Toolbar buttons ───────────────────────────────────────────────────

        private void btnZoomIn_Click(object sender, EventArgs e)  => ZoomBy(0.5);
        private void btnZoomOut_Click(object sender, EventArgs e) => ZoomBy(-0.5);

        // One is twice the size. The steps start from the zoom shown, so in and out again
        // comes back to the same picture, also from a field fitted to the screen.
        private void ZoomBy(double step)
        {
            double zoom = gmap.Zoom + step;
            if (_isMini || _follow)     // whole steps, see CenterOnData
                zoom = step > 0 ? Math.Floor(gmap.Zoom) + 1 : Math.Ceiling(gmap.Zoom) - 1;
            gmap.Zoom = Math.Max(gmap.MinZoom, Math.Min(gmap.MaxZoom, zoom));
        }

        // Keeps the ground under the pointer where it is, except when the map is centred on
        // the combine.
        private void Gmap_MouseWheel(object sender, MouseEventArgs e)
        {
            if (e.Delta == 0) return;
            PointLatLng ground = gmap.FromLocalToLatLng(e.X, e.Y);
            ZoomBy(e.Delta > 0 ? 0.25 : -0.25);
            if (_isMini || _follow) return;

            GPoint now = gmap.FromLatLngToLocal(ground);
            gmap.Position = gmap.FromLocalToLatLng(
                gmap.Width / 2 + (int)now.X - e.X, gmap.Height / 2 + (int)now.Y - e.Y);
        }

        private void btnMiniClose_Click(object sender, EventArgs e) => this.Close();
        private void btnClose_Click(object sender, EventArgs e)    => this.Close();

        private void btnPrint_Click(object sender, EventArgs e)
        {
            int idx = cboJob.SelectedIndex;
            if (idx < 0 || idx >= _jobIds.Count) return;

            int jobId = _jobIds[idx];
            string jobName = _jobNames[idx];
            string date = _groups.TryGetValue(jobId, out var group) ? group.Date : "";
            foreach (var j in Core.Database.Jobs.GetAll())
            {
                if (j.id == jobId) { date = j.date; break; }
            }

            string safeName = string.Concat((jobName + "_" + date).Split(Path.GetInvalidFileNameChars()));

            string lastFolder = Properties.Settings.Default.LastExportFolder;
            if (string.IsNullOrEmpty(lastFolder) || !Directory.Exists(lastFolder))
                lastFolder = Props.ExportFolder;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Title            = Lang.lgPrint;
                sfd.Filter           = Lang.lgPngFilter;
                sfd.InitialDirectory = lastFolder;
                sfd.FileName         = safeName + ".png";

                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                Properties.Settings.Default.LastExportFolder = Path.GetDirectoryName(sfd.FileName);
                Properties.Settings.Default.Save();

                // The map, with the legend over it as on the screen
                using (var bmp = new Bitmap(gmap.Width, gmap.Height))
                {
                    gmap.DrawToBitmap(bmp, new Rectangle(0, 0, gmap.Width, gmap.Height));
                    if (picLegend.Visible)
                    {
                        using (var g = Graphics.FromImage(bmp))
                            g.DrawImage(picLegend.Image, picLegend.Bounds);
                    }
                    bmp.Save(sfd.FileName, ImageFormat.Png);
                }

                Props.ShowMessage(string.Format(Lang.lgExported, sfd.FileName));
            }
        }

        // Re-derives every point's yield in the selected job from its stored raw
        // sensor reading using the crop's latest calibration for that harvest (see
        // CalibrationRepo.GetForJob), then repaints. Only
        // the recompute is new — RebuildSwaths already recolors purely from the
        // stored YieldRate, so no drawing logic changes.
        private void btnRecalc_Click(object sender, EventArgs e)
        {
            int idx = cboJob.SelectedIndex;
            if (idx < 0 || idx >= _jobIds.Count) return;
            int jobId = _jobIds[idx];
            if (JobGroup.IsGroup(jobId)) return;

            if (!frmMsgBox.Ask(this, Lang.lgRecalcMapPrompt, Lang.lgRecalcMap)) return;

            if (!JobRecalc.Run(this, jobId)) return;

            RebuildSwaths(Core.Database.YieldData.GetByJob(jobId), jobId, center: false);
        }

        // ── Close ─────────────────────────────────────────────────────────────

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_isMini) FormPositions.Save(this);
            ClearSwathOverlay();
            picLegend.Image?.Dispose();
            picLegend.Image = null;
            base.OnFormClosed(e);
        }
    }
}
