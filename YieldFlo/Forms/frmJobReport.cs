using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using YieldFlo.Classes;
using YieldFlo.Database;
using YieldFlo.Language;
using YieldFlo.Printing;

namespace YieldFlo.Forms
{
    public partial class frmJobReport : Form
    {
        private bool _dragging;
        private Point _dragStart;

        private readonly List<(int id, string name, string startedAt, double ha, double kg, string fieldName, string cropName, int cropId, int headerId, string notes)> _jobs
            = new List<(int, string, string, double, double, string, string, int, int, string)>();

        // Groups are in the same list, by JobGroup.ListId.
        private readonly Dictionary<int, JobGroup> _groups = new Dictionary<int, JobGroup>();

        private int _selectedJobId     = -1;
        private string _selectedName   = "";
        private string _selectedDate   = "";

        public frmJobReport()
        {
            InitializeComponent();
        }

        private void frmJobReport_Load(object sender, EventArgs e)
        {
            lblTitle.Text  = Lang.lgJobReport;
            btnPrint.Text  = Lang.lgPrint;
            ApplyTheme();
            FormPositions.Restore(this);
            this.FormClosed += (s2, ev2) => FormPositions.Save(this);
            foreach (Control c in new Control[] { pnlTitle, lblTitle })
            {
                c.MouseDown += (s, ev) => { if (ev.Button == MouseButtons.Left) { _dragging = true; _dragStart = ev.Location; } };
                c.MouseMove += (s, ev) => { if (_dragging) { Left += ev.X - _dragStart.X; Top += ev.Y - _dragStart.Y; } };
                c.MouseUp   += (s, ev) => _dragging = false;
            }
            LoadJobs();
            Core.JobStateChanged += Core_JobStateChanged;
            this.FormClosed      += (s2, ev2) => Core.JobStateChanged -= Core_JobStateChanged;
        }

        private void Core_JobStateChanged(object sender, EventArgs e)
        {
            if (InvokeRequired) { Invoke(new Action(() => Core_JobStateChanged(sender, e))); return; }
            LoadJobs();
        }

        private void ApplyTheme()
        {
            var back = Properties.Settings.Default.MainBackColour;
            var fore = Properties.Settings.Default.MainForeColour;
            var ctrl = Color.FromArgb(60, 60, 60);

            pnlTitle.BackColor      = back;
            pnlContent.BackColor    = back;
            lblTitle.ForeColor      = Color.FromArgb(180, 200, 220);

            lbJobs.BackColor = ctrl;
            lbJobs.ForeColor = fore;

            foreach (Control c in pnlContent.Controls)
            {
                if (c is Label lbl) lbl.ForeColor = fore;
                if (c is Button btn && btn != btnExportCsv)
                {
                    btn.BackColor = ctrl;
                    btn.ForeColor = Color.White;
                }
            }

            btnExportCsv.BackColor = Color.FromArgb(0, 110, 0);
            btnExportCsv.ForeColor = Color.White;
            btnPrint.BackColor = Color.FromArgb(0, 70, 130);
            btnPrint.ForeColor = Color.White;
        }

        private ColumnList _jobColumns;
        private YearRow _years;

        private void LoadJobs()
        {
            lbJobs.Items.Clear();
            _jobs.Clear();

            if (Core.Database == null) return;

            var fieldMap = new System.Collections.Generic.Dictionary<int, string>();
            foreach (var f in Core.Database.Fields.GetAll())
                fieldMap[f.id] = f.name;

            var cropMap = new System.Collections.Generic.Dictionary<int, string>();
            foreach (var c in Core.Database.Crops.GetAll())
                cropMap[c.id] = c.name;

            var jobs = Core.Database.Jobs.GetAll();
            jobs.Sort((a, b) =>
            {
                int c = string.CompareOrdinal(a.date, b.date);      // oldest first, then name
                if (c == 0) c = string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase);
                return c != 0 ? c : a.id.CompareTo(b.id);
            });

            int active = Core.Collector?.ActiveJobId ?? -1;
            string activeDate = null;
            foreach (var j in jobs) if (j.id == active) activeDate = j.date;
            if (_years == null) _years = new YearRow(this, pnlContent, lbJobs.Font, LoadJobs);
            _years.Fill(jobs.ConvertAll(j => j.date), activeDate);

            var rows = new List<string[]>();
            _groups.Clear();
            var groups = JobGroups.GetAll(Core.Database);
            void AddGroups(string before)       // after the jobs of the same day
            {
                while (groups.Count > 0 && (before == null || string.CompareOrdinal(groups[0].Date, before) < 0))
                {
                    var g = groups[0];
                    groups.RemoveAt(0);
                    if (!_years.Shows(g.Date)) continue;
                    rows.Add(new[] { g.Name, g.Date, string.Format(Lang.lgGroupCount, g.Jobs.Count) });
                    _jobs.Add((g.ListId, g.Name, g.Date, g.CountedHa, g.Kg, "", cropMap.TryGetValue(g.CropId, out string gc) ? gc : "", g.CropId, -1, ""));
                    _groups[g.ListId] = g;
                }
            }

            foreach (var j in jobs)
            {
                AddGroups(j.date);
                if (!_years.Shows(j.date)) continue;
                string date  = j.date;
                string fname = j.fieldId > 0 && fieldMap.TryGetValue(j.fieldId, out string fn) ? fn : "";
                string cname = cropMap.TryGetValue(j.cropId, out string cn) ? cn : "";
                rows.Add(new[] { j.name, date, j.combine });     // as on the map
                _jobs.Add((j.id, j.name, date, j.ha, j.kg, fname, cname, j.cropId, j.headerId, j.notes));
            }

            AddGroups(null);
            if (_jobColumns == null)
            {
                _jobColumns   = new ColumnList(lbJobs);
                lbJobs.Height = 5 * lbJobs.ItemHeight + 4;      // it had shrunk to whole rows of the old height
            }
            _jobColumns.SetRows(rows);

            int activeId  = Core.Collector?.ActiveJobId ?? -1;
            int activeIdx = activeId > 0 ? _jobs.FindIndex(j => j.id == activeId) : -1;
            lbJobs.SelectedIndex = activeIdx >= 0 ? activeIdx : NewestJob();
        }

        private int NewestJob()
        {
            int best = -1;
            for (int i = 0; i < _jobs.Count; i++)
            {
                if (_groups.ContainsKey(_jobs[i].id)) continue;
                int c = best < 0 ? 1 : string.CompareOrdinal(_jobs[i].startedAt, _jobs[best].startedAt);
                if (c > 0 || (c == 0 && _jobs[i].id > _jobs[best].id)) best = i;
            }
            return best;
        }

        private void lbJobs_SelectedIndexChanged(object sender, EventArgs e)
        {
            int idx = lbJobs.SelectedIndex;
            if (idx < 0 || idx >= _jobs.Count)
            {
                ClearSummary();
                return;
            }

            var job = _jobs[idx];
            _selectedJobId = job.id;
            _selectedName  = job.name;
            _selectedDate  = job.startedAt;

            lblReportJobName.Text  = job.name;
            lblReportField.Text    = string.IsNullOrEmpty(job.fieldName) ? $"{Lang.lgFieldColon} --" : $"{Lang.lgFieldColon} {job.fieldName}";
            lblReportCrop.Text     = string.IsNullOrEmpty(job.cropName)  ? $"{Lang.lgCrop} --"       : $"{Lang.lgCrop} {job.cropName}";
            lblReportNotes.Text         = job.notes;
            lblReportNotesTitle.Visible = !string.IsNullOrEmpty(job.notes);
            lblReportNotes.Visible      = !string.IsNullOrEmpty(job.notes);

            double testWeight  = Props.CropTestWeight(job.cropId);
            _groups.TryGetValue(job.id, out var group);
            double ha = job.ha;
            string both = "";
            ShowGroupLines(group != null);
            if (group != null)
            {
                Cursor = Cursors.WaitCursor;
                try { ha = GroupGround.Ha(Core.Database, group); }
                finally { Cursor = Cursors.Default; }
                both = "  (" + CutTwice(group, ha) + ")";
                lblReportField.Text = string.Format(Lang.lgGroupCount, group.Jobs.Count);
                lblReportNotes.Text = string.Join(Environment.NewLine, GroupLines(group, testWeight));
                lblReportNotes.Visible = true;
            }
            double displayArea = Props.DisplayArea(ha);
            lblReportArea.Text = $"{Lang.lgAreaColon} {displayArea:F2} {Props.AreaUnit}{both}";

            double displayMass = Props.DisplayMass(job.kg, testWeight);
            lblReportTotal.Text = $"{Lang.lgTotalColon} {displayMass:F1} {Props.MassUnit}";

            double avgYield = ha > 0.0004 ? job.kg / ha : 0;
            double displayRate = Props.DisplayRate(avgYield, testWeight);
            lblReportAvgYield.Text = $"{Lang.lgAvgYield} {displayRate:F1} {Props.RateUnit}";

            var (pointCount, avgMoist) = Readings(job.id);

            lblReportAvgMoist.Text = $"{Lang.lgAvgMoisture} {avgMoist:F1} %";
            lblReportPoints.Text   = $"{Lang.lgDataPoints} {pointCount}";
        }

        // Point count and average moisture, from the database.
        private (int count, double moisture) Readings(int listId)
        {
            int count = 0;
            double sum = 0;
            try
            {
                var ids = new List<int>();
                if (_groups.TryGetValue(listId, out var g)) foreach (var j in g.Jobs) ids.Add(j.Id);
                else ids.Add(listId);
                foreach (int id in ids)
                    foreach (var p in Core.Database.YieldData.GetByJob(id)) { sum += p.Moisture; count++; }
            }
            catch { }
            return (count, count > 0 ? sum / count : 0);
        }

        private static string CutTwice(JobGroup group, double ha) => string.Format(Lang.lgGroupTwice,
            Props.DisplayArea(group.CountedHa - ha).ToString("F1") + " " + Props.AreaUnit);

        private static List<string> GroupLines(JobGroup group, double testWeight)
        {
            var lines = new List<string>();
            foreach (var j in group.Jobs)
                lines.Add($"{j.Combine}, {j.Name}: {Props.DisplayArea(j.Ha):F1} {Props.AreaUnit}, "
                    + $"{Props.DisplayMass(j.Kg, testWeight):F1} {Props.MassUnit}, "
                    + $"{Props.DisplayRate(j.Ha > 0.0004 ? j.Kg / j.Ha : 0, testWeight):F1} {Props.RateUnit}");
            return lines;
        }

        // The jobs of a group are listed where a job has its notes, with the title's room too.
        private Font _noteFont, _lineFont;
        private bool _groupLines;
        private void ShowGroupLines(bool on)
        {
            if (on == _groupLines) return;
            _groupLines = on;
            if (_noteFont == null)
            {
                _noteFont = lblReportNotes.Font;
                _lineFont = new Font(_noteFont.FontFamily, 11.25f);
            }
            int up = on ? lblReportNotesTitle.Height + 4 : -(lblReportNotesTitle.Height + 4);
            lblReportNotes.Top    -= up;
            lblReportNotes.Height += up;
            lblReportNotes.Font    = on ? _lineFont : _noteFont;
        }

        private void ClearSummary()
        {
            ShowGroupLines(false);
            _selectedJobId = -1;
            _selectedName  = "";
            _selectedDate  = "";
            lblReportJobName.Text  = "--";
            lblReportField.Text    = $"{Lang.lgFieldColon} --";
            lblReportCrop.Text     = $"{Lang.lgCrop} --";
            lblReportNotes.Text         = "";
            lblReportNotesTitle.Visible = false;
            lblReportNotes.Visible      = false;
            lblReportArea.Text     = $"{Lang.lgAreaColon} --";
            lblReportTotal.Text    = $"{Lang.lgTotalColon} --";
            lblReportAvgYield.Text = $"{Lang.lgAvgYield} --";
            lblReportAvgMoist.Text = $"{Lang.lgAvgMoisture} --";
            lblReportPoints.Text   = $"{Lang.lgDataPoints} --";
        }

        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (_selectedJobId == -1)
            {
                Props.ShowMessage(Lang.lgSelectJobFirst, "", 3000, true);
                return;
            }

            string lastFolder = Properties.Settings.Default.LastExportFolder;
            if (string.IsNullOrEmpty(lastFolder) || !Directory.Exists(lastFolder))
                lastFolder = Props.ExportFolder;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Title            = Lang.lgExportCsv;
                sfd.Filter           = Lang.lgCsvFilter;
                sfd.InitialDirectory = lastFolder;
                string safeName      = string.Concat((_selectedName + "_" + _selectedDate).Split(Path.GetInvalidFileNameChars()));
                sfd.FileName         = safeName + ".csv";

                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                Properties.Settings.Default.LastExportFolder = Path.GetDirectoryName(sfd.FileName);
                Properties.Settings.Default.Save();

                string path = _groups.TryGetValue(_selectedJobId, out var group)
                    ? CsvExporter.ExportGroup(group, sfd.FileName)
                    : CsvExporter.ExportJob(_selectedJobId, _selectedName, sfd.FileName);
                if (path != null)
                    Props.ShowMessage(string.Format(Lang.lgExported, path));
                else
                    Props.ShowMessage(Lang.lgExportFailed, "", 3000, true);
            }
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (_selectedJobId == -1)
            {
                Props.ShowMessage(Lang.lgSelectJobFirst, "", 3000, true);
                return;
            }

            int idx = lbJobs.SelectedIndex;
            if (idx < 0 || idx >= _jobs.Count) return;
            var job = _jobs[idx];

            // Resolve header description (crop name is already on the job tuple)
            string cropName   = job.cropName;
            string headerDesc = "";
            foreach (var h in Core.Database.Headers.GetAll())
                if (h.id == job.headerId)
                {
                    double dispW = Props.IsMetric ? h.widthM : h.widthM * 3.28084;
                    string wu = Props.LengthUnit;
                    headerDesc = $"{h.name}  ({dispW:F1} {wu})";
                    break;
                }

            var (pointCount, avgMoist) = Readings(job.id);
            _groups.TryGetValue(job.id, out var group);
            double ha = group != null ? GroupGround.Ha(Core.Database, group) : job.ha;

            // Build RTF content in a hidden RichTextBox
            var rtb = new RichTextBox { Font = new Font("Courier New", 10f), Visible = false };
            rtb.CreateControl();

            void AddLine(string text, bool bold = false)
            {
                Font cur = rtb.SelectionFont ?? rtb.Font;
                rtb.SelectionFont = new Font(cur, bold ? FontStyle.Bold : FontStyle.Regular);
                rtb.AppendText(text + Environment.NewLine);
            }
            void AddRow(string label, string value)
            {
                Font cur = rtb.SelectionFont ?? rtb.Font;
                rtb.SelectionFont = new Font(cur, FontStyle.Regular);
                rtb.AppendText(label.PadRight(16) + value + Environment.NewLine);
            }

            string rule = new string('─', 42);

            AddLine(Lang.lgJobReport, bold: true);
            AddLine(rule);
            AddLine("");
            AddRow(Lang.lgJobColon,   job.name);
            AddRow(Lang.lgDateColon,  job.startedAt);
            if (!string.IsNullOrEmpty(job.fieldName)) AddRow(Lang.lgFieldColon, job.fieldName);
            if (!string.IsNullOrEmpty(cropName))      AddRow(Lang.lgCrop,       cropName);
            if (!string.IsNullOrEmpty(headerDesc))    AddRow(Lang.lgHeader,     headerDesc);
            AddLine("");
            AddLine(rule);

            double testWeight  = Props.CropTestWeight(job.cropId);
            double displayArea = Props.DisplayArea(ha);
            double displayMass = Props.DisplayMass(job.kg, testWeight);
            double avgYield    = ha > 0.0004 ? job.kg / ha : 0;
            double displayRate = Props.DisplayRate(avgYield, testWeight);

            AddRow(Lang.lgAreaColon,   $"{displayArea:F2} {Props.AreaUnit}");
            AddRow(Lang.lgTotalColon,  $"{displayMass:F1} {Props.MassUnit}");
            AddRow(Lang.lgAvgYield,    $"{displayRate:F1} {Props.RateUnit}");
            AddRow(Lang.lgAvgMoisture, $"{avgMoist:F1} %");
            AddRow(Lang.lgDataPoints,  $"{pointCount}");
            AddLine(rule);

            if (group != null)
            {
                AddLine(CutTwice(group, ha));
                AddLine("");
                foreach (string line in GroupLines(group, testWeight)) AddLine(line);
            }

            if (!string.IsNullOrEmpty(job.notes))
            {
                AddLine("");
                AddLine(Lang.lgNotes, bold: true);
                AddLine(job.notes);
            }

            string docName = $"{job.name}_{job.startedAt}";
            new RichTextBoxPrinterRTF(rtb).Print(docName);
            rtb.Dispose();
        }

        private void btnReportClose_Click(object sender, EventArgs e)   => this.Close();
    }
}
