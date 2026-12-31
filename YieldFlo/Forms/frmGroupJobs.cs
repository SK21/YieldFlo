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
    /// Groups of jobs of one crop and year: the ones there are, and suggestions from where the
    /// jobs were cut. Choosing one ticks its jobs.
    /// </summary>
    public partial class frmGroupJobs : Form
    {
        private class Crop
        {
            public int Id;
            public string Name;
            public override string ToString() => Name;
        }

        private readonly int _startJobId;
        private List<GroupJob> _all = new List<GroupJob>();
        private Dictionary<int, string> _fields = new Dictionary<int, string>();
        private double _testWeight;
        private bool _filling;

        private bool  _dragging;
        private Point _dragStart;

        public frmGroupJobs(int startJobId)
        {
            _startJobId = startJobId;
            InitializeComponent();
            Core.Tls.FitText(this);
        }

        private void frmGroupJobs_Load(object sender, EventArgs e)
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

            lvGroups.Columns.Add(Lang.lgColGroup, 190);
            lvGroups.Columns.Add(Lang.lgColJobs,   55, HorizontalAlignment.Right);
            lvGroups.Columns.Add(Lang.lgColStatus, 112);
            lvJobs.Columns.Add(Lang.lgColDate,    142);     // includes the tick box
            lvJobs.Columns.Add(Lang.lgColJobName, 190);
            lvJobs.Columns.Add(Lang.lgColCombine, 100);
            lvJobs.Columns.Add(Props.AreaUnit,     68, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Props.MassUnit,     80, HorizontalAlignment.Right);
            lvJobs.StateImageList = frmMenuJobsImport.TickBoxes(28);
            KeyboardHelper.Wire(this, txtName, Lang.lgGroupName);

            _fields = Core.Database.Fields.GetAll().ToDictionary(f => f.id, f => f.name);
            ReadJobs();

            // Opens on the job chosen on the Jobs page, or the newest.
            var start = _all.FirstOrDefault(j => j.Id == _startJobId) ?? _all.LastOrDefault();
            var used = new HashSet<int>(_all.Select(j => j.CropId));
            _filling = true;
            foreach (var c in Core.Database.Crops.GetAll().Where(c => used.Contains(c.id)).OrderBy(c => c.name, StringComparer.CurrentCultureIgnoreCase))
            {
                cboCrop.Items.Add(new Crop { Id = c.id, Name = c.name });
                if (c.id == start?.CropId) cboCrop.SelectedIndex = cboCrop.Items.Count - 1;
            }
            _filling = false;
            FillYears(start == null ? "" : YearOf(start));
        }

        // Not the active job: its area and total are still changing.
        private void ReadJobs()
        {
            int active = Core.Collector?.ActiveJobId ?? -1;
            JobGroups.GetAll(Core.Database);        // clears groups with one job left
            _all = JobGroups.AllJobs(Core.Database).Where(j => j.Id != active).ToList();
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
                if (c is Label) c.ForeColor = fore;
                else { c.BackColor = ctrl; c.ForeColor = Color.White; }
            btnGroup.BackColor = Color.FromArgb(0, 90, 0);
        }

        private static string YearOf(GroupJob j) => j.Date.Substring(0, Math.Min(4, j.Date.Length));
        private int CropId => (cboCrop.SelectedItem as Crop)?.Id ?? -1;

        private void FillYears(string year)
        {
            _filling = true;
            if (YearFilter.Chosen != "") year = YearFilter.Chosen;
            cboYear.Items.Clear();
            foreach (string y in _all.Where(j => j.CropId == CropId).Select(YearOf).Distinct()) cboYear.Items.Add(y);
            int at = cboYear.Items.IndexOf(year);
            cboYear.SelectedIndex = at >= 0 ? at : cboYear.Items.Count - 1;     // else the newest
            _filling = false;
            LoadLists(0);
        }

        private void cboCrop_SelectedIndexChanged(object sender, EventArgs e) { if (!_filling) FillYears(cboYear.Text); }
        private void cboYear_SelectedIndexChanged(object sender, EventArgs e) { if (!_filling) { YearFilter.Choose(cboYear.Text); LoadLists(0); } }

        // ── The lists ────────────────────────────────────────────────────────

        private JobGroup Selected => lvGroups.SelectedItems.Count > 0 ? lvGroups.SelectedItems[0].Tag as JobGroup : null;

        private void LoadLists(int selectGroupId)
        {
            _testWeight = Props.CropTestWeight(CropId);
            var jobs = _all.Where(j => j.CropId == CropId && YearOf(j) == cboYear.Text).ToList();
            var groups = JobGroups.GetAll(Core.Database).Where(g => g.Jobs.Any(j => jobs.Any(x => x.Id == j.Id))).ToList();

            List<JobGroup> suggested;
            Cursor = Cursors.WaitCursor;
            try { suggested = GroupGround.Suggest(Core.Database, jobs, groups); }
            finally { Cursor = Cursors.Default; }
            foreach (var s in suggested) if (s.Name == null) s.Name = NameFor(s.Jobs);

            _filling = true;
            lvGroups.Items.Clear();
            foreach (var g in groups.Select(g => (g, saved: true)).Concat(suggested.Select(g => (g, saved: false)))
                         .OrderBy(x => x.g.Date, StringComparer.Ordinal).ThenByDescending(x => x.saved))
            {
                var item = new ListViewItem(g.g.Name) { Tag = g.g };
                item.SubItems.Add(g.g.Jobs.Count.ToString());
                item.SubItems.Add(g.saved ? Lang.lgGroupGrouped : Lang.lgGroupSuggested);
                if (!g.saved) item.ForeColor = Color.Orange;
                item.Name = g.saved ? "saved" : "";
                lvGroups.Items.Add(item);
            }
            lvGroups.Items.Add(new ListViewItem(Lang.lgGroupNew));

            lvJobs.Items.Clear();
            foreach (var j in jobs)
            {
                var item = new ListViewItem(j.Date) { Tag = j };
                item.SubItems.Add(j.Name);
                item.SubItems.Add(j.Combine);
                item.SubItems.Add(Props.DisplayArea(j.Ha).ToString("N1"));
                item.SubItems.Add(Props.DisplayMass(j.Kg, _testWeight).ToString(Props.IsMetric ? "N1" : "N0"));
                lvJobs.Items.Add(item);
            }
            _filling = false;

            int at = lvGroups.Items.Cast<ListViewItem>().ToList()
                .FindIndex(i => selectGroupId > 0 && i.Name == "saved" && ((JobGroup)i.Tag).Id == selectGroupId);
            if (at < 0) at = Math.Max(0, lvGroups.Items.Cast<ListViewItem>().ToList()
                .FindIndex(i => (i.Tag as JobGroup)?.Jobs.Any(j => j.Id == _startJobId) == true));
            lvGroups.Items[at].Selected = true;
            lvGroups.Items[at].EnsureVisible();
        }

        // The field of the largest job.
        private string NameFor(IEnumerable<GroupJob> jobs)
        {
            var j = jobs.OrderByDescending(x => x.Ha).FirstOrDefault();
            if (j == null) return "";
            return _fields.TryGetValue(j.FieldId, out string f) && f != "" ? f : j.Name;
        }

        private void lvGroups_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_filling || lvGroups.SelectedItems.Count == 0) return;
            var g = Selected;
            _filling = true;
            foreach (ListViewItem item in lvJobs.Items)
            {
                var j = (GroupJob)item.Tag;
                item.Checked   = g != null && g.Jobs.Any(x => x.Id == j.Id);
                item.ForeColor = InOther(j) ? Color.Gray : Color.White;
            }
            txtName.Text = g?.Name ?? "";
            _filling = false;
            btnUngroup.Enabled = lvGroups.SelectedItems[0].Name == "saved";
            ShowTicked();
        }

        private bool InOther(GroupJob j) => j.GroupId > 0 && j.GroupId != (Selected?.Id ?? 0);

        private List<GroupJob> Ticked() =>
            lvJobs.Items.Cast<ListViewItem>().Where(i => i.Checked).Select(i => (GroupJob)i.Tag).ToList();

        private void ShowTicked()
        {
            var t = Ticked();
            lblTicked.Text = t.Count == 0 ? Lang.lgGroupHint
                : string.Format(Lang.lgGroupTicked, t.Count, Props.DisplayArea(t.Sum(j => j.Ha)).ToString("N1") + " " + Props.AreaUnit);
            btnGroup.Enabled = t.Count > 1;
        }

        private void lvJobs_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (!_filling && InOther((GroupJob)lvJobs.Items[e.Index].Tag)) e.NewValue = CheckState.Unchecked;
        }

        private void lvJobs_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_filling) return;
            if (txtName.Text == "" && e.Item.Checked) txtName.Text = NameFor(Ticked());
            ShowTicked();
        }

        // A touch anywhere on the row ticks it. On the box itself Windows already does.
        private void lvJobs_MouseClick(object sender, MouseEventArgs e)
        {
            var hit = lvJobs.HitTest(e.Location);
            if (hit.Item == null || hit.Location == ListViewHitTestLocations.StateImage) return;
            hit.Item.Checked = !hit.Item.Checked;
        }

        // ── Buttons ──────────────────────────────────────────────────────────

        // Asks when a ticked job was also cut in another field. Not when only the name changes.
        private bool GroundOk(List<GroupJob> jobs)
        {
            var g = Selected;
            if (g != null && g.Id > 0 && jobs.All(j => j.GroupId == g.Id)) return true;

            List<GroupGround.FarGround> far;
            Cursor = Cursors.WaitCursor;
            try { far = GroupGround.Far(Core.Database, jobs); }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmGroupJobs/GroundOk: " + ex.Message);
                return true;
            }
            finally { Cursor = Cursors.Default; }
            if (far.Count == 0) return true;

            var lines = far.Take(5).Select(f => string.Format(Lang.lgGroupFar, f.Job.Name, f.Job.Combine,
                Props.DisplayArea(f.Ha).ToString("N1") + " " + Props.AreaUnit,
                Props.IsMetric ? (f.Metres / 1000).ToString("N1") + " km" : (f.Metres / 1609.344).ToString("N1") + " mi",
                f.From.ToString("g"))).ToList();
            if (far.Count > 5) lines.Add("...");
            string nl = Environment.NewLine;
            return frmMsgBox.Ask(this, string.Join(nl, lines) + nl + nl + Lang.lgGroupFarAsk);
        }

        private void btnGroup_Click(object sender, EventArgs e)
        {
            var t = Ticked();
            if (t.Count < 2 || !GroundOk(t)) return;
            string name = txtName.Text.Trim();
            if (name == "") name = NameFor(t);
            Change(() => JobGroups.Save(Core.Database, Selected?.Id ?? 0, name, t.Select(j => j.Id)));
        }

        private void btnUngroup_Click(object sender, EventArgs e)
        {
            var g = Selected;
            if (g != null) Change(() => { JobGroups.Ungroup(Core.Database, g.Id); return 0; });
        }

        private void Change(Func<int> work)
        {
            int id = 0;
            try { id = work(); }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmGroupJobs: " + ex.Message);
                Props.ShowMessage(ex.Message, "", 5000, true);
            }
            ReadJobs();
            LoadLists(id);
            Core.RaiseJobStateChanged();        // the map and report lists
        }

        private void btnGroupClose_Click(object sender, EventArgs e) => this.Close();
    }
}
