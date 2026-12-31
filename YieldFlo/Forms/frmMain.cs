using System;
using System.Drawing;
using System.Windows.Forms;
using YieldFlo.Classes;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    public partial class frmMain : Form
    {
        // Status message fade timer
        private System.Windows.Forms.Timer _msgTimer;
        private int _msgCountdown;

        // Borderless drag
        private bool _dragging;
        private System.Drawing.Point _dragStart;

        public frmMain()
        {
            InitializeComponent();
            Core.Tls.FitText(pnlSensors);
        }

        // ── Startup / Shutdown ────────────────────────────────────────────────

        private void frmMain_Load(object sender, EventArgs e)
        {
            ApplyTheme();

            // No title bar and no title label to grab — wire dragging onto every
            // non-button surface (panels, labels) so the form is draggable from
            // anywhere except the toolbar's icon buttons.
            WireDragRecursive(this);

            RestorePosition();
            Core.Initialize(this);
            if (Core.IsUserExitRequested) return;   // could not start
            Core.UpdateDisplay += Core_UpdateDisplay;
            Core.JobStateChanged += Core_JobStateChanged;
            Core.OtherField += Core_OtherField;
            Core.ColorChanged += Core_ColorChanged;

            _msgTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _msgTimer.Tick += MsgTimer_Tick;

            UpdateStatusBar();
            SetJobButtons(Core.Collector?.IsRecording ?? false);
        }

        private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!Core.AppShutDown(e))
            {
                e.Cancel = true;
                return;
            }
            SavePosition();
        }

        private void SavePosition()
        {
            // Windows reports a false position for a minimized window
            if (WindowState != FormWindowState.Normal) return;

            Properties.Settings.Default.MainFormX = this.Location.X;
            Properties.Settings.Default.MainFormY = this.Location.Y;
            Properties.Settings.Default.Save();
        }

        private void RestorePosition()
        {
            int x = Properties.Settings.Default.MainFormX;
            int y = Properties.Settings.Default.MainFormY;
            if (x == -1 && y == -1) return;     // nothing saved yet
            FormPositions.MoveTo(this, new Point(x, y));
        }

        /// <summary>
        /// The layout is fixed-size, so never stay maximized. Windows can maximize
        /// the window itself (tablet mode, or a shortcut set to run maximized).
        /// </summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Maximized && IsHandleCreated)
                BeginInvoke((Action)(() => WindowState = FormWindowState.Normal));
        }

        // ── Theme ─────────────────────────────────────────────────────────────

        private void ApplyTheme()
        {
            var back = Properties.Settings.Default.MainBackColour;
            var fore = Properties.Settings.Default.MainForeColour;
            var dispBack = Properties.Settings.Default.DisplayBackColour;
            var dispFore = Properties.Settings.Default.DisplayForeColour;

            // this.BackColor stays White — it shows through the 2px Padding as the border
            pnlToolbar.BackColor = back;
            pnlGauges.BackColor = back;
            pnlTotals.BackColor = back;
            pnlSensors.BackColor = back;

            lblYield.BackColor = dispBack;
            lblYield.ForeColor = dispFore;
            lblMoisture.BackColor = dispBack;
            lblMoisture.ForeColor = dispFore;

            lblYieldTitle.ForeColor = fore;
            lblMoistureTitle.ForeColor = fore;
            lblTotArea.ForeColor = fore;
            lblTotTotal.ForeColor = fore;
            lblTotRate.ForeColor = fore;
            lblWorkRate.ForeColor = fore;
            lblMoistureUnit.ForeColor = System.Drawing.Color.White;

            pnlSensor1.BackColor = Color.FromArgb(30, 120, 30);
            pnlSensor2.BackColor = Color.FromArgb(30, 120, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Form BackColor = White shows through the 2px Padding as the border.
            // No drawing needed here — child controls can't paint outside Padding.
        }

        // ── Drag (no title bar) ───────────────────────────────────────────────
        private void Drag_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStart = e.Location;
            }
        }

        private void Drag_MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                this.Left += e.X - _dragStart.X;
                this.Top += e.Y - _dragStart.Y;
            }
        }

        private void Drag_MouseUp(object sender, MouseEventArgs e)
        {
            if (_dragging) SavePosition();
            _dragging = false;
        }

        // Wires drag onto every descendant control except Buttons (the toolbar's
        // icon buttons need their Click behaviour, not drag). Recurses into panels
        // so labels/bars nested several levels deep (e.g. inside pnlGauges/pnlYield)
        // are draggable too.
        private void WireDragRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (!(c is Button))
                {
                    c.MouseDown += Drag_MouseDown;
                    c.MouseMove += Drag_MouseMove;
                    c.MouseUp   += Drag_MouseUp;
                }
                if (c.HasChildren) WireDragRecursive(c);
            }
        }

        // ── Core events ───────────────────────────────────────────────────────

        private void Core_UpdateDisplay(object sender, EventArgs e)
        {
            UpdateGauges();
            UpdateStatusBar();
            CheckModuleTimeout();
        }

        private void Core_JobStateChanged(object sender, EventArgs e)
        {
            bool active = Core.Collector.IsRecording;
            SetJobButtons(active);
            UpdateStatusBar();
        }

        // Posted, so the position that raised it is recorded first. Recording carries on
        // while the question is open.
        private void Core_OtherField(object sender, EventArgs e) => BeginInvoke((Action)AskOtherField);

        private void AskOtherField()
        {
            var col = Core.Collector;
            int jobId = col.ActiveJobId;
            if (jobId <= 0 || Core.IsShuttingDown) return;

            System.Media.SystemSounds.Exclamation.Play();
            // The main form is hidden while the mini screen is up.
            bool stay = frmMsgBox.Ask(Visible ? this : null, Lang.lgOtherField, col.ActiveJobName);
            if (col.ActiveJobId != jobId) return;

            if (stay)
            {
                col.AcceptField();
                return;
            }

            col.StopJob();
            Core.RaiseJobStateChanged();
            FormManager.ShowForm(new frmMenuJobs());
        }

        private void Core_ColorChanged(object sender, EventArgs e)
        {
            ApplyTheme();
            UpdateGauges();
            this.Invalidate();
        }

        // ── Gauge updates ─────────────────────────────────────────────────────

        private void UpdateGauges()
        {
            if (Core.IsShuttingDown) return;

            double yield = Props.DisplayRate(Core.Yield?.SmoothedYield ?? 0);
            double moisture = Core.LastMoistureOk ? Core.LastMoisture + Core.ActiveMoistureOffset : 0;

            lblYield.Text = yield.ToString("F1");
            lblYieldUnit.Text = Props.RateUnit;
            lblMoisture.Text = moisture > 0 ? moisture.ToString("F1") : "--.-";

            // Bar 1 — Elevator flow (raw obstruction ratio, 0–100%)
            double flow = Math.Min(1.0, Math.Max(0, Core.FlowReading));
            pnlSensor1Fill.Width = (int)(pnlSensor1.Width * flow);
            lblSensor1Value.Text = (flow * 100).ToString("F0") + "%";

            // Bar 2 — Moisture (0–30% range mapped to full bar width)
            const double MaxMoisture = 30.0;
            double moistRatio = Math.Min(1.0, Math.Max(0, moisture / MaxMoisture));
            pnlSensor2Fill.Width = (int)(pnlSensor2.Width * moistRatio);
            lblSensor2Value.Text = moisture > 0 ? moisture.ToString("F1") + "%" : "--";
            pnlSensor2Fill.BackColor = moisture > 0
                ? Color.FromArgb(50, 150, 220)   // blue for moisture
                : Color.FromArgb(80, 80, 80);

            double area = Props.DisplayArea(Core.Collector.TotalHa);
            double total = Props.DisplayMass(Core.Collector.TotalKg);
            double avg = Props.DisplayRate(Core.Collector.AverageYield);

            double workRate = Props.DisplayMass(Core.Yield?.SmoothedWorkRate ?? 0);   // t/hr metric, bu/hr imperial

            lblTotArea.Text = $"{area:F1} {Props.AreaUnit}";
            lblTotTotal.Text = Props.IsMetric ? $"{total:F1} {Props.MassUnit}" : $"{total:F0} {Props.MassUnit}";
            lblTotRate.Text = $"{avg:F1} {Props.RateUnit}";
            lblWorkRate.Text = Props.IsMetric ? $"{workRate:F1} {Props.MassUnit}{Lang.lgPerHour}" : $"{workRate:F0} {Props.MassUnit}{Lang.lgPerHour}";
        }

        // Okabe-Ito colorblind-safe palette: bluish-green / vermillion instead of
        // plain LimeGreen / Red, which are hard to tell apart under red-green color
        // vision deficiency (the most common type). Separated by hue AND luminance
        // so the difference survives protanopia/deuteranopia/tritanopia.
        private static readonly Color StatusOk  = OkabeIto.BluishGreen;
        private static readonly Color StatusBad = OkabeIto.Vermillion;

        private void UpdateStatusBar()
        {
            // Changes without a button press when the module reports a work switch or the
            // GPS source is changed.
            if (Core.Collector != null && Core.Collector.ManuallyPaused != _shownPaused) SetJobButtons(true);

            bool gpsOk = Core.GPS.IsConnected;
            bool modOk = Core.ModuleConnected
                && (DateTime.UtcNow - Core.LastModuleReceive).TotalSeconds < 5;

            // A module can be talking normally while its sensor sees nothing, and
            // that case used to read exactly like a healthy one — green bar,
            // packets arriving, zeros being recorded as real no-flow readings.
            // The module field reports the link only; the sensor gets its own say
            // in the job field below, because a blind sensor pauses recording and
            // that is where the operator already looks to see recording state.
            //
            // Only while grain should be flowing, though. The module reports
            // SensorOK from "was there a sensor edge in the last 500 ms", so a
            // still elevator reads exactly like a dead sensor — the two are not
            // distinguishable from the packet. Parked, between jobs, or on the
            // headland with the header up, a quiet sensor is not a fault and
            // warning about it just teaches the operator to ignore the label.
            //
            // Deliberately not gated on IsRecording alone: a sensor fault calls
            // AutoPause(), which clears IsRecording, so the warning would switch
            // itself off the instant it fired.
            bool harvesting = gpsOk
                && Core.Collector != null
                && Core.Collector.ActiveJobId > 0
                && (Core.Collector.IsRecording || Core.Collector.IsAutoPaused)
                && Core.Collector.HarvestActive;

            bool sensorBad = harvesting
                && (Core.Collector.SensorFault || (!Core.LastSensor1Valid && !Core.SensorHeld));

            // The comp-wire fault is deliberately NOT behind `harvesting`. The
            // reason SensorOK needs that gate does not apply here: the module
            // raises this only while edges are actively arriving and none is
            // surviving to commit, which a still elevator cannot produce. So it
            // cannot cry wolf on a parked machine, and showing it the moment the
            // elevator spins up is the entire point — it is a configuration fault
            // worth catching in the yard rather than after a day of empty passes.
            bool compFault = Core.LastCompFault;

            lblStatusGPS.Text = Lang.lgGPS;
            lblStatusGPS.ForeColor = gpsOk ? StatusOk : StatusBad;

            lblStatusModule.Text = Lang.lgModule;
            lblStatusModule.ForeColor = modOk ? StatusOk : StatusBad;

            // Only alternate while the sensor is actually faulted — a label that
            // blinks all day is one the operator learns to stop reading. Nothing
            // to say when the module itself is down: that is already red, and the
            // sensor's state is unknowable without packets.
            // Comp first when both are up: it names a cause, where "no sensor"
            // only reports the symptom it produces.
            if (modOk && (compFault || sensorBad) && SensorAlertPhase())
            {
                lblStatusJob.Text = compFault ? Lang.lgNoComp : Lang.lgNoSensor;
                lblStatusJob.ForeColor = OkabeIto.Orange;
            }
            else if (gpsOk && WaitingForStart && SensorAlertPhase())
            {
                lblStatusJob.Text = Lang.lgPressStart;
                lblStatusJob.ForeColor = OkabeIto.Orange;
            }
            else if (gpsOk && modOk && WaitingForWorkSwitch && SensorAlertPhase())
            {
                lblStatusJob.Text = Lang.lgWorkSwitchOff;
                lblStatusJob.ForeColor = OkabeIto.Orange;
            }
            else if (Core.Collector.ActiveJobId > 0)
            {
                bool recording = Core.Collector.IsRecording;
                string jobName = Core.Collector.ActiveJobName.Length > 0 ? Core.Collector.ActiveJobName : Lang.lgActiveJob;
                if (recording && !Core.LastDataWriteOk)
                {
                    lblStatusJob.Text = jobName + Lang.lgDataWriteError;
                    lblStatusJob.ForeColor = StatusBad;
                }
                else
                {
                    lblStatusJob.Text = FitJobStatus(jobName, recording ? Lang.lgJobStatusOn : OffStatus(gpsOk, modOk),
                        lblStatusJob.Font, lblStatusJob.Width);
                    lblStatusJob.ForeColor = recording ? StatusOk : OkabeIto.Orange;
                }
                //lblStatusJob.Font      = new System.Drawing.Font("Microsoft Sans Serif", recording ? 9F : 7F, System.Drawing.FontStyle.Bold);
            }
            else
            {
                lblStatusJob.Text = Lang.lgNoActiveJob;
                lblStatusJob.ForeColor = Color.Silver;
                //lblStatusJob.Font      = new System.Drawing.Font("Microsoft Sans Serif", 7F, System.Drawing.FontStyle.Bold);
            }
        }

        /// <summary>Only the work switch keeps the job from recording.</summary>
        private static bool WaitingForWorkSwitch =>
            Core.Collector != null
            && Core.Collector.ActiveJobId > 0
            && !Core.Collector.IsRecording
            && !Core.Collector.ManuallyPaused
            && Core.WorkSwitchFitted && !Core.WorkSwitchOn
            && (Core.GPS.IsSerial || Core.GPS.SectionsActive);

        /// <summary>
        /// Why an active job isn't recording: the sections, or just Off. Just
        /// Off when paused by hand, or when GPS or module data is missing, which has its own label.
        /// </summary>
        private static string OffStatus(bool gpsOk, bool modOk)
        {
            var col = Core.Collector;
            if (!gpsOk || !modOk || col.ManuallyPaused || col.HarvestActive) return Lang.lgJobStatusOff;
            if (!Core.GPS.IsSerial && !Core.GPS.SectionsActive) return Lang.lgJobSectionsOff;
            return Lang.lgJobStatusOff;
        }

        // Shortens the job name when needed, so the status after it always shows.
        private static string FitJobStatus(string name, string status, Font font, int width)
        {
            bool Fits(string text) => TextRenderer.MeasureText(text, font).Width <= width;
            if (Fits(name + status)) return name + status;
            while (name.Length > 1 && !Fits(name + "..." + status)) name = name.Substring(0, name.Length - 1).TrimEnd();
            return name + "..." + status;
        }

        /// <summary>
        /// Moving with a job that Start hasn't been pressed for. Only without AOG or a work
        /// switch, when nothing else would begin recording. Not while the last grain drains.
        /// </summary>
        private static bool WaitingForStart =>
            Core.Collector != null
            && Core.Collector.UsesStartPause
            && Core.Collector.ManuallyPaused
            && !Core.Collector.IsRecording
            && Core.GPS.Speed > 1;

        /// <summary>
        /// Which half of the 2-second alternation the sensor alert is in. Taken
        /// from the wall clock rather than a tick counter so the swap stays even
        /// no matter how often UpdateStatusBar() happens to be called.
        /// </summary>
        private static bool SensorAlertPhase()
        {
            return (DateTime.UtcNow.Ticks / (TimeSpan.TicksPerSecond * 2)) % 2 == 1;
        }

        private void CheckModuleTimeout()
        {
            if (Core.ModuleConnected &&
                (DateTime.UtcNow - Core.LastModuleReceive).TotalSeconds > 5)
            {
                Core.ModuleConnected = false;
                // Module-reported state does not outlive the module. Left set, a
                // comp fault latched at the moment of a dropout would go on
                // blaming the comp wire for every later sensor fault.
                Core.LastCompFault = false;
                Core.WorkSwitchOn = false;
            }
        }

        // ── Toolbar buttons ───────────────────────────────────────────────────

        private void btnMenu_Click(object sender, EventArgs e)
        {
            FormManager.ShowForm(new frmMenu());
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (Core.Collector.IsRecording && !Core.Collector.ManuallyPaused) return;

            if (Core.Collector.ActiveJobId > 0)
            {
                // Resume paused job
                Core.Collector.ResumeJob();
                SetJobButtons(true);
                Core.RaiseJobStateChanged();
            }
            else
            {
                // Open Jobs menu to configure and start a new job
                FormManager.ShowForm(new frmMenuJobs());
            }
        }

        private void btnPause_Click(object sender, EventArgs e)
        {
            Core.Collector.PauseJob();
            SetJobButtons(false);
            Core.RaiseJobStateChanged();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            if (!frmMsgBox.Ask(this, Lang.lgStopJobPrompt, Lang.lgStopJob)) return;

            Core.Collector.StopJob();
            SetJobButtons(false);
            Core.RaiseJobStateChanged();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Core.RequestUserExit();
        }

        private void btnMini_Click(object sender, EventArgs e)
        {
            this.Hide();
            new frmMini().Show();
        }

        // Full-strength colours for each job button when it is available.
        // Okabe-Ito: same hues used for the status-bar dots, so "good/active" and
        // "warning/paused" mean the same color everywhere. Stop is neutral: red looked
        // like a warning, and it is never the next step.
        private static readonly Color StartActive = OkabeIto.BluishGreen;
        private static readonly Color PauseActive = OkabeIto.Orange;
        private static readonly Color StopActive  = Color.FromArgb(60, 60, 60);
        // Shared "unavailable" look — clearly off, not just a dimmed word.
        private static readonly Color BtnOffBack   = Color.FromArgb(40, 40, 40);
        private static readonly Color BtnOffFore   = Color.FromArgb(95, 95, 95);
        private static readonly Color BtnOffBorder = Color.FromArgb(70, 70, 70);

        private bool _shownPaused;

        private void SetJobButtons(bool jobActive)
        {
            // jobActive param is ignored — button states are derived from the job
            // lifecycle, not the moment-to-moment IsRecording flag. IsRecording
            // toggles automatically as AOG sections come on/off (every headland
            // turn), which must NOT restyle the buttons or the operator sees Start
            // "light up" mid-harvest and thinks they need to press it.
            var col = Core.Collector;
            bool hasJob = col != null && col.ActiveJobId > 0;
            bool manuallyPaused = hasJob && col.ManuallyPaused;
            _shownPaused = manuallyPaused;

            // Start (▶) = create a new job (none active) or resume a manually
            // paused one. Icon is constant; availability shows via lit/dark colour.
            btnStart.Enabled = !hasJob || manuallyPaused;
            // Pause = manually pause an armed/recording job (pointless once paused).
            btnPause.Enabled = hasJob && !manuallyPaused;
            // Stop = end the job; available whenever a job exists.
            btnStop.Enabled  = hasJob;

            StyleJobButton(btnStart, StartActive);
            StyleJobButton(btnPause, PauseActive);
            StyleJobButton(btnStop,  StopActive);
            if (btnStop.Enabled)
            {
                // Available, but not the next step: looks like Menu.
                btnStop.FlatAppearance.BorderColor = btnMenu.FlatAppearance.BorderColor;
                btnStop.FlatAppearance.BorderSize  = btnMenu.FlatAppearance.BorderSize;
            }
        }

        // Make availability obvious at a glance: an enabled button shows its
        // full colour with a bright border; a disabled one goes flat dark grey
        // so it plainly reads as "off" rather than a slightly greyed word.
        private static void StyleJobButton(Button btn, Color activeBack)
        {
            if (btn.Enabled)
            {
                btn.BackColor = activeBack;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(230, 230, 230);
                btn.FlatAppearance.BorderSize  = 2;
            }
            else
            {
                btn.BackColor = BtnOffBack;
                btn.ForeColor = BtnOffFore;
                btn.FlatAppearance.BorderColor = BtnOffBorder;
                btn.FlatAppearance.BorderSize  = 1;
            }
        }

        // ── Status message ────────────────────────────────────────────────────

        public void ShowStatusMessage(string message, bool isError)
        {
            lblStatusMsg.BackColor = pnlStatus.BackColor;
            lblStatusMsg.Text = message;
            lblStatusMsg.ForeColor = isError ? Color.Red : Color.Yellow;
            lblStatusMsg.Visible = true;
            lblStatusMsg.BringToFront();
            _msgCountdown = 10;
            _msgTimer.Start();
        }

        private void MsgTimer_Tick(object sender, EventArgs e)
        {
            _msgCountdown--;
            if (_msgCountdown <= 0)
            {
                lblStatusMsg.Visible = false;
                lblStatusMsg.Text = "";
                _msgTimer.Stop();
            }
        }
    }
}
