using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using YieldFlo.Classes;
using YieldFlo.Database;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    public partial class frmMenuJobs : Form
    {
        private bool _dragging;
        private Point _dragStart;
        private readonly List<int> _cropIds    = new List<int>();
        private readonly List<int> _headerIds  = new List<int>();
        private readonly List<int> _profileIds = new List<int>();
        private readonly List<int> _fieldIds   = new List<int>();

        private readonly List<(int jobId, string jobName, string status, string startedAt, int profileId, int cropId, int headerId, int fieldId, double ha, double kg, string fieldName, string notes, bool imported, string combine)> _jobData
            = new List<(int, string, string, string, int, int, int, int, double, double, string, string, bool, string)>();

        private int  _sortCol = 2;   // Date by default
        private bool _sortAsc = true;  // oldest first
        private YearRow _years;
        private bool _creatingNew = false;  // true between New (prepare) and Save (commit)

        private string[] _colNames;


        public frmMenuJobs()
        {
            InitializeComponent();
            Core.Tls.FitText(this);
        }

        private void frmMenuJobs_Load(object sender, EventArgs e)
        {
            _colNames = new string[] { Lang.lgColJobName, Lang.lgColStatus, Lang.lgColDate, Props.AreaUnit, Lang.lgColField };
            ApplyTheme();
            FormPositions.Restore(this);
            this.FormClosed += (s2, ev2) => FormPositions.Save(this);
            foreach (Control c in new Control[] { pnlTitle, lblTitle })
            {
                c.MouseDown += (s, ev) => { if (ev.Button == MouseButtons.Left) { _dragging = true; _dragStart = ev.Location; } };
                c.MouseMove += (s, ev) => { if (_dragging) { Left += ev.X - _dragStart.X; Top += ev.Y - _dragStart.Y; } };
                c.MouseUp   += (s, ev) => _dragging = false;
            }

            LoadCombos();
            LoadRecentJobs();
            SelectInitialJob();
            this.Shown += frmMenuJobs_Shown;
            Core.FieldListChanged   += Core_FieldListChanged;
            Core.CropListChanged    += Core_CropListChanged;
            Core.HeaderListChanged  += Core_HeaderListChanged;
            Core.ProfileListChanged += Core_ProfileListChanged;
            Core.JobStateChanged    += Core_JobStateChanged;
            this.FormClosed += (s, ev) =>
            {
                Core.FieldListChanged   -= Core_FieldListChanged;
                Core.CropListChanged    -= Core_CropListChanged;
                Core.HeaderListChanged  -= Core_HeaderListChanged;
                Core.ProfileListChanged -= Core_ProfileListChanged;
                Core.JobStateChanged    -= Core_JobStateChanged;
            };
        }

        private void Core_FieldListChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke((Action)RefreshFieldCombo);
        }

        private void Core_CropListChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke((Action)RefreshCropCombo);
        }

        private void Core_HeaderListChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke((Action)RefreshHeaderCombo);
        }

        private void Core_ProfileListChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke((Action)RefreshProfileCombo);
        }

        // Start, Pause and Stop on the main screen work while this page is open.
        private void Core_JobStateChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke((Action)UpdateResume);
        }

        // Only with no active job: a paused one is continued with Start.
        private void UpdateResume()
        {
            btnResume.Enabled = Core.Collector.ActiveJobId <= 0 && Core.Database.Jobs.LastClosed() > 0;
            // The import holds the database, and a recording job needs it every second.
            btnImport.Enabled = Core.Collector.ActiveJobId <= 0;
        }

        private void RefreshFieldCombo()
        {
            int cur = cboField.SelectedIndex >= 0 ? _fieldIds[cboField.SelectedIndex] : -1;
            cboField.Items.Clear(); _fieldIds.Clear();
            cboField.Items.Add(Lang.lgNone); _fieldIds.Add(-1);
            foreach (var f in Core.Database.Fields.GetAll())
            { cboField.Items.Add(f.name); _fieldIds.Add(f.id); }
            int idx = _fieldIds.IndexOf(cur);
            cboField.SelectedIndex = idx >= 0 ? idx : 0;
        }

        // Metric doesn't use the bushel weight.
        private static string CropText(string name, double testWeight) =>
            Props.IsMetric ? name : $"{name}  ({testWeight:F0} {Props.TestWeightUnit})";

        private void RefreshCropCombo()
        {
            int cur = cboCrop.SelectedIndex >= 0 ? _cropIds[cboCrop.SelectedIndex] : -1;
            cboCrop.Items.Clear(); _cropIds.Clear();
            foreach (var c in Core.Database.Crops.GetAll())
            { cboCrop.Items.Add(CropText(c.name, c.testWeight)); _cropIds.Add(c.id); }
            int idx = _cropIds.IndexOf(cur);
            cboCrop.SelectedIndex = idx >= 0 ? idx : (cboCrop.Items.Count > 0 ? 0 : -1);
        }

        private void RefreshHeaderCombo()
        {
            int cur = cboHeader.SelectedIndex >= 0 ? _headerIds[cboHeader.SelectedIndex] : -1;
            cboHeader.Items.Clear(); _headerIds.Clear();
            foreach (var h in Core.Database.Headers.GetAll())
            { double w = Props.IsMetric ? h.widthM : h.widthM * 3.28084; string wu = Props.LengthUnit; string wf = Props.IsMetric ? "F2" : "F1"; cboHeader.Items.Add($"{h.name}  ({w.ToString(wf)} {wu})"); _headerIds.Add(h.id); }
            int idx = _headerIds.IndexOf(cur);
            cboHeader.SelectedIndex = idx >= 0 ? idx : (cboHeader.Items.Count > 0 ? 0 : -1);
        }

        private void RefreshProfileCombo()
        {
            FillProfiles(cboProfile.SelectedIndex >= 0 ? _profileIds[cboProfile.SelectedIndex] : -1);
        }

        /// <summary>
        /// Lists this combine's profiles and selects one. Another combine's profile is only
        /// listed when it is the one to select, for a job imported from it.
        /// </summary>
        private void FillProfiles(int selectId)
        {
            var imported = Core.Database.Profiles.ImportedIds();
            cboProfile.Items.Clear(); _profileIds.Clear();
            foreach (var p in Core.Database.Profiles.GetAll())
            {
                if (imported.Contains(p.id) && p.id != selectId) continue;
                cboProfile.Items.Add(p.name); _profileIds.Add(p.id);
            }
            int idx = _profileIds.IndexOf(selectId);
            cboProfile.SelectedIndex = idx >= 0 ? idx : (cboProfile.Items.Count > 0 ? 0 : -1);
        }

        private void frmMenuJobs_Shown(object sender, EventArgs e)
        {
            KeyboardHelper.Wire(this, txtJobName, Lang.lgKbJobName);
            KeyboardHelper.Wire(this, txtNotes, Lang.lgKbNotes, append: true);
            btnJobsClose.Focus();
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
                c.ForeColor = fore;
                if (c is Button btn)   { btn.BackColor  = ctrl; btn.ForeColor  = Color.White; }
                if (c is TextBox tb)   { tb.BackColor   = ctrl; tb.ForeColor   = Color.White; }
                if (c is ComboBox cb)  { cb.BackColor = ctrl; cb.ForeColor = Color.White; }
                if (c is ListView lv)  { lv.BackColor   = ctrl; lv.ForeColor   = Color.White; }
                if (c is TextBox tb2 && tb2 != txtJobName) { tb2.BackColor = ctrl; tb2.ForeColor = Color.White; }
            }
            btnSave.BackColor   = Color.FromArgb(0, 90, 0);
            btnDelete.BackColor = Color.FromArgb(100, 0, 0);
        }

        private void LoadCombos()
        {
            cboCrop.Items.Clear();    _cropIds.Clear();
            cboHeader.Items.Clear();  _headerIds.Clear();
            cboField.Items.Clear();   _fieldIds.Clear();

            foreach (var c in Core.Database.Crops.GetAll())
            { cboCrop.Items.Add(CropText(c.name, c.testWeight)); _cropIds.Add(c.id); }

            foreach (var h in Core.Database.Headers.GetAll())
            { double w = Props.IsMetric ? h.widthM : h.widthM * 3.28084; string wu = Props.LengthUnit; string wf = Props.IsMetric ? "F2" : "F1"; cboHeader.Items.Add($"{h.name}  ({w.ToString(wf)} {wu})"); _headerIds.Add(h.id); }

            cboField.Items.Add(Lang.lgNone); _fieldIds.Add(-1);
            foreach (var f in Core.Database.Fields.GetAll())
            { cboField.Items.Add(f.name); _fieldIds.Add(f.id); }

            SetDefaultSelections();
        }

        private void SetDefaultSelections()
        {
            int ci = _cropIds.IndexOf(Core.ActiveCropId);
            cboCrop.SelectedIndex = ci >= 0 ? ci : (cboCrop.Items.Count > 0 ? 0 : -1);
            int hi = _headerIds.IndexOf(Core.ActiveHeaderId);
            cboHeader.SelectedIndex = hi >= 0 ? hi : (cboHeader.Items.Count > 0 ? 0 : -1);
            FillProfiles(Core.ActiveProfileId);
            cboField.SelectedIndex = 0;  // default "(none)"
            txtJobName.Text = Lang.lgJobNamePrefix + DateTime.Now.ToString("yyyyMMdd-HHmm");
        }

        // showJobId is listed whatever year was chosen.
        private void LoadRecentJobs(int showJobId = -1)
        {
            var jobs = Core.Database.Jobs.GetAll();
            string DateOf(int id) { foreach (var j in jobs) if (j.id == id) return j.date; return null; }
            if (_years == null) _years = new YearRow(this, pnlContent, lvJobs.Font, YearChanged);
            _years.Fill(jobs.ConvertAll(j => j.date), DateOf(Core.Collector.ActiveJobId), DateOf(showJobId));

            _jobData.Clear();
            foreach (var j in jobs)
            {
                if (!_years.Shows(j.date)) continue;
                int fi = _fieldIds.IndexOf(j.fieldId);
                string fname = fi > 0 ? (string)cboField.Items[fi] : "";
                _jobData.Add((j.id, j.name, j.status, j.date, j.profileId, j.cropId, j.headerId, j.fieldId, j.ha, j.kg, fname, j.notes, j.imported, j.combine));
            }
            SortJobs();
            UpdateResume();
        }

        private void RefreshListFromData()
        {
            // From the row, not by its place: _jobData is already the new list.
            int selJobId = lvJobs.SelectedItems.Count > 0 ? (int)lvJobs.SelectedItems[0].Tag : -1;
            lvJobs.Items.Clear();
            for (int i = 0; i < _jobData.Count; i++)
            {
                var j = _jobData[i];
                var item = lvJobs.Items.Add(j.jobName);
                item.Tag = j.jobId;
                item.SubItems.Add(StatusText(j.imported, j.combine, j.status));
                item.SubItems.Add(j.startedAt);
                item.SubItems.Add(Props.DisplayArea(j.ha).ToString("F1"));
                item.SubItems.Add(j.fieldName);
            }
            int newSel = _jobData.FindIndex(j => j.jobId == selJobId);
            if (newSel >= 0) { lvJobs.Items[newSel].Selected = true; lvJobs.Items[newSel].EnsureVisible(); }
        }

        // Which combine an imported job came from; it is always complete.
        private static string StatusText(bool imported, string combine, string status) =>
            imported && combine.Length > 0 ? combine : LangCodes.JobStatus(status);

        private void SortJobs()
        {
            _jobData.Sort((a, b) =>
            {
                int cmp = _sortCol switch
                {
                    0 => string.Compare(a.jobName,   b.jobName,   StringComparison.OrdinalIgnoreCase),
                    1 => string.Compare(StatusText(a.imported, a.combine, a.status), StatusText(b.imported, b.combine, b.status), StringComparison.CurrentCultureIgnoreCase),
                    2 => string.Compare(a.startedAt, b.startedAt, StringComparison.Ordinal),
                    3 => a.ha.CompareTo(b.ha),
                    4 => string.Compare(a.fieldName, b.fieldName, StringComparison.OrdinalIgnoreCase),
                    _ => 0
                };
                if (cmp == 0) cmp = string.Compare(a.jobName, b.jobName, StringComparison.CurrentCultureIgnoreCase);
                if (cmp == 0) cmp = a.jobId.CompareTo(b.jobId);
                return _sortAsc ? cmp : -cmp;
            });
            for (int i = 0; i < lvJobs.Columns.Count; i++)
                lvJobs.Columns[i].Text = i == _sortCol ? _colNames[i] + (_sortAsc ? " ▲" : " ▼") : _colNames[i];
            RefreshListFromData();
        }

        private void YearChanged()
        {
            LoadRecentJobs();
            if (!_creatingNew) SelectInitialJob();      // else it would replace the draft
        }

        private void SelectInitialJob()
        {
            if (_jobData.Count == 0) return;

            // Prefer the currently active job; fall back to the most recent
            int activeId = Core.Collector.ActiveJobId;
            int idx = activeId > 0 ? _jobData.FindIndex(j => j.jobId == activeId) : -1;
            if (idx < 0)
            {
                idx = 0;
                for (int i = 1; i < _jobData.Count; i++)
                {
                    int c = string.CompareOrdinal(_jobData[i].startedAt, _jobData[idx].startedAt);
                    if (c > 0 || (c == 0 && _jobData[i].jobId > _jobData[idx].jobId)) idx = i;
                }
            }

            lvJobs.Items[idx].Selected = true;
            lvJobs.Items[idx].EnsureVisible();
        }

        private void lvJobs_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool selected = lvJobs.SelectedIndices.Count > 0;
            btnLoad.Enabled   = selected;
            btnDelete.Enabled = selected;

            if (!selected)
            {
                btnSave.Enabled = false;
                txtNotes.Text   = "";
                return;
            }

            int idx = lvJobs.SelectedIndices[0];
            if (idx < 0 || idx >= _jobData.Count) return;

            var job = _jobData[idx];

            _creatingNew = false;   // selecting an existing job leaves draft mode —
                                     // set before cboField.SelectedIndex below so the
                                     // field->name auto-fill doesn't clobber job.jobName

            txtJobName.Text = job.jobName;
            txtNotes.Text   = job.notes;

            int ci = _cropIds.IndexOf(job.cropId);
            if (ci >= 0) cboCrop.SelectedIndex = ci;

            int hi = _headerIds.IndexOf(job.headerId);
            if (hi >= 0) cboHeader.SelectedIndex = hi;

            FillProfiles(job.profileId);
            btnLoad.Enabled = !job.imported;

            int fi = _fieldIds.IndexOf(job.fieldId);
            cboField.SelectedIndex = fi >= 0 ? fi : 0;

            btnSave.Enabled = true;
        }

        // ── New ───────────────────────────────────────────────────────────────
        private void btnNew_Click(object sender, EventArgs e)
        {
            // Prepare an editable draft only — nothing is written to the DB and no
            // job is started until Save is pressed (see CreateAndStartNewJob).
            _creatingNew = true;
            lvJobs.SelectedItems.Clear();   // leave "edit existing job" mode
            SetDefaultSelections();         // default name + current crop/header/profile, field (none)
            txtNotes.Text = "";
            btnSave.Enabled   = true;
            btnLoad.Enabled   = false;
            btnDelete.Enabled = false;
            cboField.Focus();
        }

        // Defaults the job name to the selected field plus today's date, but only
        // while drafting a new job — picking a field while browsing/editing an
        // existing job (lvJobs_SelectedIndexChanged) must not overwrite its name.
        private void cboField_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_creatingNew) return;
            if (cboField.SelectedIndex <= 0) return;   // "(none)" - leave job name as-is

            txtJobName.Text = cboField.Text;
        }

        // Commit a prepared draft: create the job, then start it (which closes and
        // saves any job currently active). Called from Save when in draft mode.
        private void CreateAndStartNewJob(string name)
        {
            if (cboCrop.SelectedIndex < 0 || _cropIds.Count == 0)
            { Props.ShowMessage(Lang.lgSelectCropFirst, "", 3000, true); return; }
            if (cboHeader.SelectedIndex < 0 || _headerIds.Count == 0)
            { Props.ShowMessage(Lang.lgSelectHeaderFirst, "", 3000, true); return; }

            // Guard against accidentally abandoning a job in progress. Prompt
            // whenever a job is active, including while auto-paused (e.g. a headland
            // turn), since IsRecording briefly drops to false there.
            if (Core.Collector.ActiveJobId > 0)
            {
                using var dlg = new frmMsgBox(string.Format(Lang.lgSwitchJobPrompt,
                    Core.Collector.ActiveJobName, name));
                dlg.ShowDialog(this);
                if (!dlg.Result) return;
            }

            int cropId    = _cropIds[cboCrop.SelectedIndex];
            int headerId  = _headerIds[cboHeader.SelectedIndex];
            int profileId = cboProfile.SelectedIndex >= 0 ? _profileIds[cboProfile.SelectedIndex] : 1;
            int fieldId   = cboField.SelectedIndex   >= 0 ? _fieldIds[cboField.SelectedIndex]     : -1;

            int jobId = Core.Database.Jobs.Create(name, profileId, cropId, headerId, fieldId);
            string notes = txtNotes.Text.Trim();
            if (notes.Length > 0)
                Core.Database.Jobs.Update(jobId, name, cropId, headerId, profileId, fieldId, notes);

            // Start it: apply config, mark Active, then switch the collector —
            // which saves and closes the previously active job. Totals start at zero.
            Core.LoadJobConfig(profileId, cropId, headerId);
            Core.Database.Jobs.Reopen(jobId);
            Core.Collector.LoadJob(jobId, name, 0, 0);
            Core.RaiseJobStateChanged();

            _creatingNew = false;
            LoadRecentJobs(jobId);

            int idx = _jobData.FindIndex(j => j.jobId == jobId);
            if (idx >= 0)
            {
                lvJobs.Items[idx].Selected = true;
                lvJobs.Items[idx].EnsureVisible();
            }
        }

        // ── Resume (the job stopped most recently) ────────────────────────────
        private void btnResume_Click(object sender, EventArgs e)
        {
            int lastId = Core.Database.Jobs.LastClosed();
            if (_jobData.FindIndex(j => j.jobId == lastId) < 0) LoadRecentJobs(lastId);     // another year is shown
            int idx = _jobData.FindIndex(j => j.jobId == lastId);
            if (idx >= 0) StartSelectedJob(_jobData[idx]);
        }

        // ── Load (resume selected job and start recording) ────────────────────
        private void btnLoad_Click(object sender, EventArgs e)
        {
            if (lvJobs.SelectedIndices.Count == 0)
            { Props.ShowMessage(Lang.lgSelectJobFirst, "", 3000, true); return; }

            int idx = lvJobs.SelectedIndices[0];
            if (idx < 0 || idx >= _jobData.Count) return;

            StartSelectedJob(_jobData[idx]);
        }

        // ── Import (jobs from another combine's database) ─────────────────────
        private void btnImport_Click(object sender, EventArgs e)
        {
            string path;
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title  = Lang.lgImportPickFile;
                ofd.Filter = "YieldFlo (*.db)|*.db";
                string last = Properties.Settings.Default.LastImportFolder;
                if (!string.IsNullOrEmpty(last) && Directory.Exists(last)) ofd.InitialDirectory = last;
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                path = ofd.FileName;
            }
            Properties.Settings.Default.LastImportFolder = Path.GetDirectoryName(path);
            Properties.Settings.Default.Save();

            if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(Core.Database.FilePath), StringComparison.OrdinalIgnoreCase))
            { Props.ShowMessage(Lang.lgImportSameFile, "", 3000, true); return; }

            JobImporter importer;
            Cursor = Cursors.WaitCursor;
            try { importer = new JobImporter(Core.Database.FilePath, path); }
            catch (Exception ex)
            {
                Props.WriteErrorLog("frmMenuJobs/Import: " + ex.Message);
                Props.ShowMessage(Lang.lgImportFailed + " " + ex.Message, "", 5000, true);
                return;
            }
            finally { Cursor = Cursors.Default; }

            bool changed;
            using (importer)
            using (var frm = new frmMenuJobsImport(importer))
            {
                frm.ShowDialog(this);
                changed = frm.Imported;
            }
            if (!changed) return;

            LoadCombos();
            LoadRecentJobs();
            SelectInitialJob();
            Core.RaiseFieldListChanged();
            Core.RaiseCropListChanged();
            Core.RaiseHeaderListChanged();
            Core.RaiseProfileListChanged();
            Core.RaiseJobStateChanged();        // the map and report lists
        }

        // ── Save (create new or update existing) ─────────────────────────────
        private void btnSave_Click(object sender, EventArgs e)
        {
            string name = txtJobName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            { Props.ShowMessage(Lang.lgEnterJobName, "", 2000, true); return; }

            // Draft from New: create and start the job.
            if (_creatingNew)
            {
                CreateAndStartNewJob(name);
                return;
            }

            // Otherwise update the selected existing job.
            if (lvJobs.SelectedIndices.Count == 0) return;

            int idx = lvJobs.SelectedIndices[0];
            if (idx < 0 || idx >= _jobData.Count) return;

            var job2      = _jobData[idx];
            int cropId    = cboCrop.SelectedIndex    >= 0 ? _cropIds[cboCrop.SelectedIndex]       : job2.cropId;
            int headerId  = cboHeader.SelectedIndex  >= 0 ? _headerIds[cboHeader.SelectedIndex]   : job2.headerId;
            int profileId = cboProfile.SelectedIndex >= 0 ? _profileIds[cboProfile.SelectedIndex] : job2.profileId;
            int fieldId   = cboField.SelectedIndex   >= 0 ? _fieldIds[cboField.SelectedIndex]     : job2.fieldId;

            int savedJobId = _jobData[idx].jobId;
            Core.Database.Jobs.Update(savedJobId, name, cropId, headerId, profileId, fieldId, txtNotes.Text.Trim());

            if (savedJobId == Core.Collector.ActiveJobId)
            {
                Core.Collector.RenameActiveJob(name);
                Core.Yield.TestWeightLbsBu = Props.CropTestWeight(cropId);  // bushels on the main screen
            }

            LoadRecentJobs(savedJobId);

            int newIdx = _jobData.FindIndex(j => j.jobId == savedJobId);
            if (newIdx >= 0)
            {
                lvJobs.Items[newIdx].Selected = true;
                lvJobs.Items[newIdx].EnsureVisible();
            }
        }

        // ── Delete ────────────────────────────────────────────────────────────
        private void btnScale_Click(object sender, EventArgs e)
        {
            int jobId = lvJobs.SelectedIndices.Count > 0 ? _jobData[lvJobs.SelectedIndices[0]].jobId : -1;
            using (var frm = new frmScaleWeights(jobId)) frm.ShowDialog(this);
        }

        private void btnGroups_Click(object sender, EventArgs e)
        {
            int jobId = lvJobs.SelectedIndices.Count > 0 ? _jobData[lvJobs.SelectedIndices[0]].jobId : -1;
            using (var frm = new frmGroupJobs(jobId)) frm.ShowDialog(this);
        }

        private void btnSplit_Click(object sender, EventArgs e)
        {
            if (lvJobs.SelectedIndices.Count == 0) return;
            int jobId = _jobData[lvJobs.SelectedIndices[0]].jobId;
            if (jobId == Core.Collector.ActiveJobId) { Props.ShowMessage(Lang.lgSplitActive, "", 3000, true); return; }

            int result;
            Cursor = Cursors.WaitCursor;
            using (var frm = new frmSplitJob(jobId))
            {
                Cursor = Cursors.Default;
                frm.ShowDialog(this);
                result = frm.ResultJobId;
            }
            if (result <= 0) return;

            LoadRecentJobs(result);
            int idx = _jobData.FindIndex(j => j.jobId == result);
            if (idx >= 0)
            {
                lvJobs.Items[idx].Selected = true;
                lvJobs.Items[idx].EnsureVisible();
            }
            Core.RaiseJobStateChanged();        // the map and report lists
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (lvJobs.SelectedIndices.Count == 0)
            { Props.ShowMessage(Lang.lgSelectJobFirst, "", 3000, true); return; }

            if (Core.Database.Jobs.GetAll().Count <= 1) { Props.ShowMessage(Lang.lgMustHaveOneJob, "", 2000, true); return; }

            int idx = lvJobs.SelectedIndices[0];
            if (idx < 0 || idx >= _jobData.Count) return;

            var job = _jobData[idx];

            if (job.jobId == Core.Collector.ActiveJobId)
            {
                Props.ShowMessage(string.Format(Lang.lgCannotDeleteActiveJob, job.jobName), "", 3000, true);
                return;
            }

            using var dlg = new frmMsgBox(string.Format(Lang.lgDeleteJobPrompt, job.jobName));
            dlg.ShowDialog(this);
            if (!dlg.Result) return;

            Core.Database.Jobs.Delete(job.jobId);
            LoadRecentJobs();
            SetDefaultSelections();
            btnSave.Enabled = btnLoad.Enabled = btnDelete.Enabled = false;
        }

        private void StartSelectedJob((int jobId, string jobName, string status, string startedAt, int profileId, int cropId, int headerId, int fieldId, double ha, double kg, string fieldName, string notes, bool imported, string combine) job)
        {
            // Recording into it would mix this combine's grain with the other one's.
            if (job.imported) { Props.ShowMessage(Lang.lgImportedNoLoad, "", 3000, true); return; }

            int activeId = Core.Collector.ActiveJobId;
            if (activeId > 0 && activeId != job.jobId)
            {
                string activeName = Core.Collector.ActiveJobName;
                using var dlg = new frmMsgBox(string.Format(Lang.lgSwitchJobPrompt, activeName, job.jobName));
                dlg.ShowDialog(this);
                if (!dlg.Result) return;
            }

            int profileId = job.profileId > 0 ? job.profileId : Core.ActiveProfileId;
            int cropId    = job.cropId    > 0 ? job.cropId    : Core.ActiveCropId;
            int headerId  = job.headerId  > 0 ? job.headerId  : Core.ActiveHeaderId;

            Core.LoadJobConfig(profileId, cropId, headerId);
            // The list can be older than the job's totals: it is read when the page opens.
            double ha = job.ha, kg = job.kg;
            if (activeId == job.jobId)
            {
                ha = Core.Collector.TotalHa;
                kg = Core.Collector.TotalKg;
            }
            else
            {
                foreach (var j in Core.Database.Jobs.GetAll())
                    if (j.id == job.jobId) { ha = j.ha; kg = j.kg; break; }
            }

            Core.Database.Jobs.Reopen(job.jobId);
            Core.Collector.LoadJob(job.jobId, job.jobName, ha, kg);
            Core.RaiseJobStateChanged();
            LoadRecentJobs(job.jobId);
            SelectInitialJob();
        }

        private void lvJobs_ColumnClick(object sender, System.Windows.Forms.ColumnClickEventArgs e)
        {
            if (_sortCol == e.Column) _sortAsc = !_sortAsc;
            else { _sortCol = e.Column; _sortAsc = true; }
            SortJobs();
        }

        private void lvJobs_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e) => e.DrawDefault = true;

        private void lvJobs_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            bool selected = e.Item.Selected;
            Color back = selected ? SystemColors.Highlight : lvJobs.BackColor;
            Color fore = selected ? SystemColors.HighlightText : lvJobs.ForeColor;
            using (var brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, lvJobs.Font, e.Bounds, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void btnJobsClose_Click(object sender, EventArgs e)  => this.Close();
    }
}
