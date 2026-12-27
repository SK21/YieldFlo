using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using YieldFlo.Classes;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    /// <summary>
    /// Scale weights of finished jobs of one combine, crop and year. Corrects the jobs to them,
    /// and works out the Yield Factor they give together.
    /// </summary>
    public partial class frmScaleWeights : Form
    {
        // Any factor would do: the total is proportional to it. This one keeps the rounding of
        // each point's yield to 0.1 kg/ha small.
        private const double RefFactor = 100;

        private class Row
        {
            public int Id, HeaderId;
            public string Date, Name, Field;
            public double Ha, Kg, ScaleKg, CalFactor, RefKg;
            public bool Ticked;
            /// <summary>The factor that gives the scale weight, or 0.</summary>
            public double Factor => ScaleKg > 0 && RefKg > 0 ? RefFactor * ScaleKg / RefKg : 0;
            public bool Corrected => CalFactor > 0 && (ScaleKg <= 0 || Math.Abs(Kg - ScaleKg) < 0.001 * ScaleKg);
        }

        private class Choice
        {
            public int Id;
            public string Text;
            public override string ToString() => Text;
        }

        private readonly int _startJobId;
        private List<(int id, int profileId, int cropId, string year)> _all
            = new List<(int, int, int, string)>();
        private readonly List<Row> _rows = new List<Row>();
        private readonly Dictionary<int, double> _widths = new Dictionary<int, double>();
        private double _baseline, _factor, _testWeight;
        private bool _filling;

        private bool  _dragging;
        private Point _dragStart;

        public frmScaleWeights(int startJobId)
        {
            _startJobId = startJobId;
            InitializeComponent();
            Core.Tls.FitText(this);
        }

        private int ProfileId => (cboCombine.SelectedItem as Choice)?.Id ?? -1;
        private int CropId    => (cboCrop.SelectedItem as Choice)?.Id ?? -1;

        private void frmScaleWeights_Load(object sender, EventArgs e)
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

            lvJobs.Columns.Add(Lang.lgColDate,        142);     // includes the tick box
            lvJobs.Columns.Add(Lang.lgColField,       150);
            lvJobs.Columns.Add(Lang.lgColJobName,     150);
            lvJobs.Columns.Add(Props.AreaUnit,         70, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Lang.lgColRecorded,    110, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Lang.lgColScale,       130, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Lang.lgColFactor,       80, HorizontalAlignment.Right);
            lvJobs.Columns.Add(Lang.lgColStatus,      112);
            lvJobs.StateImageList = frmMenuJobsImport.TickBoxes(28);

            foreach (var h in Core.Database.Headers.GetAll()) _widths[h.id] = h.widthM;
            ShowUnit();
            LoadChoices();
        }

        private void ApplyTheme()
        {
            var back = Properties.Settings.Default.MainBackColour;
            var ctrl = Color.FromArgb(60, 60, 60);
            pnlTitle.BackColor   = back;
            pnlContent.BackColor = back;
            lblTitle.ForeColor   = Color.FromArgb(180, 200, 220);
            lvJobs.BackColor     = ctrl;
            lvJobs.ForeColor     = Color.White;
            lblFactor.ForeColor  = Properties.Settings.Default.MainForeColour;
            foreach (var cbo in new[] { cboCombine, cboCrop, cboYear }) { cbo.BackColor = ctrl; cbo.ForeColor = Color.White; }
            foreach (Control c in pnlContent.Controls)
                if (c is Button btn) { btn.BackColor = ctrl; btn.ForeColor = Color.White; }
            btnApply.BackColor = Color.FromArgb(0, 90, 0);
        }

        // ── Combine, crop and year ───────────────────────────────────────────

        private void LoadChoices()
        {
            var weighable = Core.Database.Jobs.GetScales();
            int active = Core.Collector?.ActiveJobId ?? -1;
            _all = Core.Database.Jobs.GetAll()
                .Where(j => j.id != active && j.profileId > 0 && j.cropId > 0 && weighable.ContainsKey(j.id))
                .OrderBy(j => j.date, StringComparer.Ordinal)
                .Select(j => (j.id, j.profileId, j.cropId, j.date.Substring(0, Math.Min(4, j.date.Length)))).ToList();

            // Opens on the job chosen on the Jobs page, or the newest.
            int at = _all.FindIndex(j => j.id == _startJobId);
            if (at < 0) at = _all.Count - 1;
            var start = at >= 0 ? _all[at] : (-1, -1, -1, "");

            _filling = true;
            Fill(cboCombine, Core.Database.Profiles.GetAll().Select(p => (p.id, p.name)), _all.Select(j => j.profileId), start.Item2);
            _filling = false;
            FillCrops(start.Item3, start.Item4);
        }

        private static void Fill(ComboBox cbo, IEnumerable<(int id, string name)> names, IEnumerable<int> used, int select)
        {
            var ids = new HashSet<int>(used);
            cbo.Items.Clear();
            foreach (var n in names.Where(n => ids.Contains(n.id)).OrderBy(n => n.name, StringComparer.CurrentCultureIgnoreCase))
            {
                cbo.Items.Add(new Choice { Id = n.id, Text = n.name });
                if (n.id == select) cbo.SelectedIndex = cbo.Items.Count - 1;
            }
            if (cbo.SelectedIndex < 0 && cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        private void FillCrops(int crop, string year)
        {
            _filling = true;
            Fill(cboCrop, Core.Database.Crops.GetAll().Select(c => (c.id, c.name)),
                _all.Where(j => j.profileId == ProfileId).Select(j => j.cropId), crop);
            _filling = false;
            FillYears(year);
        }

        private void FillYears(string year)
        {
            _filling = true;
            if (YearFilter.Chosen != "") year = YearFilter.Chosen;
            cboYear.Items.Clear();
            foreach (string y in _all.Where(j => j.profileId == ProfileId && j.cropId == CropId).Select(j => j.year).Distinct())
                cboYear.Items.Add(y);
            int at = cboYear.Items.IndexOf(year);
            cboYear.SelectedIndex = at >= 0 ? at : cboYear.Items.Count - 1;     // else the newest
            _filling = false;
            LoadRows();
        }

        private void cboCombine_SelectedIndexChanged(object sender, EventArgs e) { if (!_filling) FillCrops(CropId, cboYear.Text); }
        private void cboCrop_SelectedIndexChanged(object sender, EventArgs e)    { if (!_filling) FillYears(cboYear.Text); }
        private void cboYear_SelectedIndexChanged(object sender, EventArgs e)    { if (!_filling) { YearFilter.Choose(cboYear.Text); LoadRows(); } }

        // ── The list ─────────────────────────────────────────────────────────

        private double WidthOf(Row r) => _widths.TryGetValue(r.HeaderId, out double w) ? w : 9.144;    // as the map

        private void LoadRows()
        {
            _rows.Clear();
            var ids = new HashSet<int>(_all.Where(j => j.profileId == ProfileId && j.cropId == CropId && j.year == cboYear.Text).Select(j => j.id));
            _testWeight = Props.CropTestWeight(CropId);

            if (ids.Count > 0)
            {
                // One baseline for all of them, or their factors could not be put together: the
                // one of the newest job.
                _baseline = Core.Database.Calibrations.GetForJob(_all.Last(j => ids.Contains(j.id)).id, ProfileId, CropId, true).baseline;

                var fields = Core.Database.Fields.GetAll().ToDictionary(f => f.id, f => f.name);
                var scales = Core.Database.Jobs.GetScales();
                foreach (var j in Core.Database.Jobs.GetAll().Where(j => ids.Contains(j.id))
                             .OrderBy(j => j.date, StringComparer.Ordinal).ThenBy(j => j.name, StringComparer.CurrentCultureIgnoreCase))
                {
                    var s = scales[j.id];
                    var row = new Row
                    {
                        Id = j.id, HeaderId = j.headerId, Date = j.date, Name = j.name,
                        Field = fields.TryGetValue(j.fieldId, out string f) ? f : "",
                        Ha = j.ha, Kg = j.kg, ScaleKg = s.scaleKg, CalFactor = s.calFactor,
                        Ticked = s.scaleKg > 0 && s.use,
                    };
                    if (row.ScaleKg > 0) FindRefKg(row);
                    _rows.Add(row);
                }
            }
            FillList();
        }

        private void FindRefKg(Row r)
        {
            if (r.RefKg <= 0) r.RefKg = Core.Database.YieldData.TotalAt(r.Id, _baseline, RefFactor, WidthOf(r));
        }

        private string MassText(double kg) =>
            Props.DisplayMass(kg, _testWeight).ToString(Props.IsMetric ? "N2" : "N0") + " " + Props.MassUnit;

        private void FillList()
        {
            _filling = true;
            lvJobs.BeginUpdate();
            lvJobs.Items.Clear();
            foreach (var r in _rows)
            {
                var item = new ListViewItem(r.Date) { Tag = r };
                item.SubItems.Add(r.Field);
                item.SubItems.Add(r.Name);
                item.SubItems.Add(Props.DisplayArea(r.Ha).ToString("N1"));
                item.SubItems.Add(MassText(r.Kg));
                item.SubItems.Add(r.ScaleKg > 0 ? MassText(r.ScaleKg) : "--");
                double factor = r.ScaleKg > 0 ? r.Factor : r.CalFactor;
                item.SubItems.Add(factor > 0 ? factor.ToString("F2") : "--");
                item.SubItems.Add(r.Corrected ? Lang.lgScaleCorrected : "");
                item.Checked = r.Ticked;
                lvJobs.Items.Add(item);
            }
            lvJobs.EndUpdate();
            _filling = false;
            ShowFactor();
        }

        private void ShowFactor()
        {
            var used = _rows.Where(r => r.Ticked && r.Factor > 0).ToList();
            _factor = used.Count > 0 ? RefFactor * used.Sum(r => r.ScaleKg) / used.Sum(r => r.RefKg) : 0;
            lblFactor.Text = _factor > 0 ? string.Format(Lang.lgScaleFactor, _factor, _baseline, used.Count)
                // Metric is always kg, and has no unit button.
                : Props.IsMetric ? Lang.lgScaleHint : Lang.lgScaleHintUnits + " " + Lang.lgScaleHint;

            // Far from the others: a wrong ticket, a job with part of another field, or a
            // sensor that dropped out. One job can't differ from itself.
            foreach (ListViewItem item in lvJobs.Items)
            {
                var r = (Row)item.Tag;
                bool odd = r.Factor > 0 && _factor > 0 && Math.Abs(r.Factor / _factor - 1) > 0.15;
                item.ForeColor = odd ? Color.Orange : Color.White;
            }
            btnApply.Enabled = _rows.Count > 0;
        }

        private void lvJobs_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_filling || !(e.Item.Tag is Row r) || r.Ticked == e.Item.Checked) return;
            r.Ticked = e.Item.Checked;
            if (r.ScaleKg > 0) Core.Database.Jobs.SetScale(r.Id, r.ScaleKg, r.Ticked);
            ShowFactor();
        }

        // A touch on the row enters the weight; on the box Windows ticks it.
        private void lvJobs_MouseClick(object sender, MouseEventArgs e)
        {
            var hit = lvJobs.HitTest(e.Location);
            if (hit.Item == null || hit.Location == ListViewHitTestLocations.StateImage) return;
            var r = (Row)hit.Item.Tag;

            double unitKg = Props.IsMetric ? 1 : Props.EntryInBushels ? Props.KgPerBu(_testWeight) : Props.KgPerLb;
            double value;
            using (var pad = new frmNumpad(0, 10000000, Math.Round(r.ScaleKg / unitKg, 1), 1,
                                           $"{Lang.lgColScale}, {Props.EntryMassUnit}: {r.Name}"))
            {
                if (pad.ShowDialog(this) != DialogResult.OK) return;
                value = pad.ReturnValue;
            }
            EnterWeight(r, value * unitKg);
        }

        private void EnterWeight(Row r, double kg)
        {
            try
            {
                if (kg <= 0)
                {
                    // Zero is also the way back for a job corrected with the factor of others.
                    if (r.CalFactor > 0)
                    {
                        if (!frmMsgBox.Ask(this, Lang.lgScaleRestorePrompt, Lang.lgScaleWeights)) return;
                        var cal = Core.Database.Calibrations.GetForJob(r.Id, ProfileId, CropId, true);
                        Core.Database.YieldData.RecalculateJob(r.Id, cal.baseline, cal.yieldFactor, WidthOf(r), ownCal: false);
                        Core.RaiseJobStateChanged();
                    }
                    Core.Database.Jobs.SetScale(r.Id, 0, true);
                }
                else
                {
                    FindRefKg(r);
                    if (r.RefKg <= 0) { Props.ShowMessage(Lang.lgScaleNoReadings, "", 4000, true); return; }
                    Core.Database.Jobs.SetScale(r.Id, kg, true);
                }
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmScaleWeights/EnterWeight: " + ex.Message);
                Props.ShowMessage(ex.Message, "", 5000, true);
            }
            Reload();
        }

        // Keeps the ticks of jobs without a weight, which are not stored.
        private void Reload()
        {
            var ticked = new HashSet<int>(_rows.Where(r => r.Ticked && r.ScaleKg <= 0).Select(r => r.Id));
            int top = lvJobs.TopItem?.Index ?? 0;
            LoadRows();
            foreach (ListViewItem item in lvJobs.Items)
                if (ticked.Contains(((Row)item.Tag).Id)) item.Checked = true;
            if (top < lvJobs.Items.Count) lvJobs.TopItem = lvJobs.Items[top];
        }

        // ── Buttons ──────────────────────────────────────────────────────────

        private void ShowUnit()
        {
            btnUnit.Text    = Props.EntryMassUnit;
            btnUnit.Visible = !Props.IsMetric;
        }

        // The same setting as the weights on Yield Cal.
        private void btnUnit_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.ImperialMassUnit = Props.EntryInBushels ? "lbs" : "bu";
            Properties.Settings.Default.Save();
            ShowUnit();
        }

        private void btnApply_Click(object sender, EventArgs e)
        {
            var weighed = _rows.Where(r => r.Ticked && r.Factor > 0).ToList();
            var others  = _rows.Where(r => r.Ticked && r.ScaleKg <= 0).ToList();
            if (weighed.Count + others.Count == 0) { Props.ShowMessage(Lang.lgScaleNoneTicked, "", 3000, true); return; }
            if (weighed.Count == 0)                { Props.ShowMessage(Lang.lgScaleNoFactor, "", 5000, true); return; }

            if (!frmMsgBox.Ask(this, string.Format(Lang.lgScaleApplyPrompt, weighed.Count, others.Count), Lang.lgScaleWeights)) return;

            int done = 0;
            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (var r in weighed.Concat(others))
                {
                    if (r.Id == Core.Collector?.ActiveJobId) continue;
                    double factor = r.ScaleKg > 0 ? r.Factor : _factor;
                    Core.Database.YieldData.RecalculateJob(r.Id, _baseline, factor, WidthOf(r), ownCal: true, exactTotalKg: r.ScaleKg);
                    r.Ticked = r.ScaleKg > 0;       // the others are done
                    done++;
                    Props.WriteActivityLog($"Job {r.Id} corrected: {r.Kg:F0} kg, scale {r.ScaleKg:F0} kg, factor {factor:F3}, baseline {_baseline:F4}");
                }
                Props.ShowMessage(string.Format(Lang.lgScaleDone, done));
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmScaleWeights/Apply: " + ex.Message);
                Props.ShowMessage(ex.Message, "", 5000, true);
            }
            finally { Cursor = Cursors.Default; }
            Reload();
            Core.RaiseJobStateChanged();        // the map and the report
        }

        private void btnScaleClose_Click(object sender, EventArgs e) => this.Close();
    }
}
