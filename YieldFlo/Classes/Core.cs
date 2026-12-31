using System;
using System.Windows.Forms;
using YieldFlo.Communication;
using YieldFlo.Communication.Can;
using YieldFlo.Database;
using YieldFlo.Forms;
using YieldFlo.Language;

namespace YieldFlo.Classes
{
    public static class Core
    {
        // Subsystems
        public static UDPComm UDPaog;                           // GPS from AOG       recv:17777 send:15555
        public static clsGpsListener GpsListener;                // elevation from AgIO  recv:15555 on its own address
        public static clsModuleOffer ModuleOffer;
        public static clsTabletHotspot Hotspot;                // Windows Mobile Hotspot as the module's network (WiFi mode)
        public static UDPComm UDPmodule;                        // YieldFlo module    recv:30100 (WiFi mode)
        public static CanModuleComm CanModule = new CanModuleComm(); // YieldFlo module    CAN mode
        public static clsGPS GPS = new clsGPS();
        public static clsNmeaSerial GpsSerial;                 // GPS without AOG (NMEA on a COM port)
        public static clsYieldCalculator Yield;
        public static clsModuleCal ModuleCal = new clsModuleCal();
        public static clsDataCollector Collector;
        public static DB Database;

        // UI
        public static frmMain MainForm;

        // Shared tools
        public static clsTools Tls = new clsTools();

        // Live sensor state (written by UDPComm/CanModuleComm, read by UI + DataCollector)
        public static double LastMoisture     { get; set; }
        public static double LastTemperature  { get; set; }
        public static bool   LastMoistureOk   { get; set; }
        public static bool   LastTemperatureOk { get; set; }
        public static double LastSensor1      { get; set; }
        // The module's own SensorOK flag, carried alongside the reading it belongs to.
        // When it is false LastSensor1 is set to 0 — a value indistinguishable from a
        // genuine empty elevator, which is how a blind sensor used to be recorded as
        // 13,000 real no-flow points with acres and a full map behind them. Anything
        // that stores or integrates LastSensor1 must check this first.
        public static bool   LastSensor1Valid { get; set; } = true;

        // In heavy crop the sensor cuts out for a second or less at a time, and ending the
        // pass for each one lost over half the ground in some 2026 canola. A short dropout
        // is bridged with the last good reading. Anything that turns the reading into yield
        // uses FlowReading; LastSensor1 stays what the module sent.
        private const double SensorHoldSec = 2.0;
        private static DateTime _lastGoodSensor = DateTime.MinValue;
        private static DateTime _lastFlow = DateTime.MinValue;      // last reading above 0
        public static double FlowReading      { get; private set; }

        /// <summary>The sensor is out, but briefly enough to go on with the last reading.</summary>
        public static bool SensorHeld => !LastSensor1Valid
            && (DateTime.UtcNow - _lastGoodSensor).TotalSeconds < SensorHoldSec;

        /// <summary>A sensor reading from the module, over UDP or CAN.</summary>
        public static void SetSensor(bool ok, double reading)
        {
            bool cutOut = LastSensor1Valid && !ok;
            LastSensor1Valid = ok;
            LastSensor1 = ok ? reading : 0;

            // Just after a dropout the module can send a good 0, before it has timed a whole
            // paddle. That is still the dropout: a running elevator never reads 0.
            if (ok) _lastGoodSensor = DateTime.UtcNow;
            if (ok && reading > 0)
            {
                _lastFlow = DateTime.UtcNow;
                FlowReading = reading;
            }
            else if ((DateTime.UtcNow - _lastFlow).TotalSeconds >= SensorHoldSec)
            {
                FlowReading = 0;
            }

            Yield?.PushSensorReading(FlowReading);
            ModuleCal.AddReading();
            if (cutOut) Collector?.OnSensorCutOut();
        }

        // The module reporting that its comp cross-check is discarding every edge:
        // Main + Comp is selected but Comp is not wired, so one edge of each paddle
        // fails the cross-check and the other is dropped as a duplicate, and nothing
        // is ever measured. Distinct from LastSensor1Valid, which cannot tell a dead
        // sensor from a stopped elevator — this one can only be raised while edges
        // are actually arriving, so it needs no "is it harvesting" gate and is worth
        // showing the moment the elevator spins up. Carried on both transports
        // (status_flags bit 3). False on firmware that predates the flag.
        public static bool   LastCompFault    { get; set; }
        // Header work switch, status_flags bits 4 and 5. Fitted keeps its last value when
        // the module is lost, so that On going false stops recording instead of handing
        // the decision back to AOG's sections. Both false on firmware without the switch.
        public static bool   WorkSwitchFitted { get; set; }
        public static bool   WorkSwitchOn     { get; set; }
        public static int    LastNoiseCount   { get; set; }
        public static int    LastPaddleHz     { get; set; } = -1;   // paddles/s from the 1 Hz packet; -1 = not reported (old firmware)
        public static int    LastModuleRpm    { get; set; }         // elevator RPM from the 5 Hz packet; fixed reference 200 when no RPM sensor fitted
        public static int    LastMinCycleMs   { get; set; } = -1;   // shortest completed paddle cycle in the 1 Hz packet's window, ms; -1 = not reported (old firmware)
        // Leading edges the module's period gate rejected in the 1 Hz packet's window —
        // grain bridging the inter-paddle gap, caught before it could split a cycle.
        // Carried on both transports (CAN frame byte 5, UDP PGN 40002 byte 7).
        public static int    LastGateRejects  { get; set; } = -1;   // -1 = not reported (firmware predates the field)
        // The gate's own period estimate, ms — the median of recent raw leading-edge
        // intervals that its threshold is 75% of. Carried on both transports (CAN
        // frame byte 6, UDP PGN 40002 byte 8). 0 means the estimator is unarmed and
        // the gate is passing everything, which no other field reveals; comparing it
        // against 1000/LastPaddleHz measures how many spurious edges are arriving.
        public static int    LastMedianCycleMs { get; set; } = -1;  // -1 = not reported (firmware predates the field)
        /// <summary>Per-session diagnostic CSV, one row per module packet. Always running.</summary>
        public static clsDiagLogger DiagLog { get; private set; }

        public static bool   ModuleConnected  { get; set; }
        public static DateTime LastModuleReceive { get; set; }
        // From the module's identity packet (UDP PGN 40003); older firmware and CAN don't send it
        public static string ModuleFirmware { get; set; } = "";
        public static DateTime LastModuleIdentity { get; set; }
        public static bool   LastDataWriteOk  { get; set; } = true;

        // Active session configuration
        public static int    ActiveProfileId      { get; set; } = -1;
        public static int    ActiveCropId         { get; set; } = -1;
        public static int    ActiveHeaderId       { get; set; } = -1;
        public static double ActiveMoistureOffset { get; set; } = 0;
        public static double ActiveMoistScale     { get; set; } = 0.001;
        public static double ActiveTempOffset     { get; set; } = 0;
        public static double ActiveTempScale      { get; set; } = 0.0125;

        // Flags
        public static bool IsShuttingDown { get; private set; }
        public static bool IsRestarting { get; private set; }
        public static bool IsUserExitRequested { get; private set; }

        // Events
        public static event EventHandler UpdateDisplay;
        public static event EventHandler GpsUpdated;
        public static event EventHandler JobStateChanged;
        public static event EventHandler OtherField;
        public static event EventHandler FieldListChanged;
        public static event EventHandler CropListChanged;
        public static event EventHandler HeaderListChanged;
        public static event EventHandler ProfileListChanged;
        public static event EventHandler ColorChanged;
        public static event EventHandler AppExit;

        private static DateTime cStartTime;
        private static System.Timers.Timer MainTimer;

        // First run of a version with the tablet hotspot: leave it off for existing
        // users, whose module connection already works. New installs keep the default (on).
        private static void SetHotspotDefault(bool existingInstall)
        {
            var s = Properties.Settings.Default;
            if (s.HotspotDefaultSet) return;
            if (existingInstall) s.TabletHotspot = false;
            s.HotspotDefaultSet = true;
            s.Save();
        }

        public static void Initialize(frmMain frm)
        {
            try
            {
                MainForm = frm;

                Props.CheckFolders();

                // Database
                string dbPath = System.IO.Path.Combine(Props.DataFolder, "YieldFlo.db");
                bool existingInstall = System.IO.File.Exists(dbPath);
                Database = new DB(dbPath);
                Database.Initialize();

                // Yield engine
                Yield = new clsYieldCalculator();
                Yield.ProcessingDelaySec = Properties.Settings.Default.ProcessingDelaySec;
                Yield.CalRunStateChanged += (s, ev) => SaveCalRunState();
                RestoreCalRunState();
                Collector = new clsDataCollector();

                GPS.IsSerial = Properties.Settings.Default.GpsSource == "Serial";
                SeedDefaultData();
                TryResumeLastJob();

                // Load persisted comm settings
                Props.CanEnabled = Properties.Settings.Default.ModuleCommType == "CAN";
                if (Enum.TryParse(Properties.Settings.Default.CanDriver, out CanDriver cd))
                    Props.CurrentCanDriver = cd;
                Props.CanPort = Properties.Settings.Default.CanPort;

                // UDP
                UDPaog = new UDPComm(MainForm, 17777, 15555, 1461, "UDPaog", "127.255.255.255"); // send-from 1461 (RC uses 1460)
                UDPmodule = new UDPComm(MainForm, 30100, 30200, 1500, "UDPmodule");

                UDPmodule.Start();
                if (!UDPmodule.IsRunning)
                    Props.ShowMessage(Lang.lgModuleUdpFailed, "", 3000, true);

                UDPaog.Start();
                if (!UDPaog.IsRunning)
                    Props.ShowMessage(Lang.lgAogUdpFailed, "", 3000, true);

                GpsListener = new clsGpsListener(MainForm, GPS.ParsePgn214);
                GpsListener.Start();

                GpsSerial = new clsNmeaSerial(MainForm);
                ApplyGpsSource();

                // CAN (only if configured)
                if (Props.CanEnabled)
                    UseCanComm(true);

                // Tablet hotspot (WiFi mode only). Windows doesn't keep it on across a
                // reboot, so start it here; left running when the app exits
                SetHotspotDefault(existingInstall);
                Hotspot = new clsTabletHotspot();
                Hotspot.Enabled = Properties.Settings.Default.TabletHotspot && !Props.CanEnabled;
                if (Hotspot.Enabled) Hotspot.StartAsync();
                ModuleOffer = new clsModuleOffer();     // "module in range but not set up?" prompt

                // 1-second status timer
                MainTimer = new System.Timers.Timer(1000);
                MainTimer.Elapsed += MainTimer_Elapsed;
                MainTimer.AutoReset = true;
                MainTimer.Enabled = true;

                // One diagnostic CSV per session, started before any packet can
                // arrive so a fault in the first seconds is still captured.
                DiagLog = new clsDiagLogger();
                DiagLog.Start();

                Props.WriteActivityLog("Started", true);
                cStartTime = DateTime.Now;
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.lgCouldNotStart + ex.Message, Lang.lgFatalError,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                IsUserExitRequested = true;     // or the main form refuses to close
                Application.Exit();
            }
        }

        public static bool AppShutDown(FormClosingEventArgs e)
        {
            bool allow = IsUserExitRequested || IsRestarting
                || e.CloseReason == CloseReason.WindowsShutDown
                || e.CloseReason == CloseReason.TaskManagerClosing;

            if (allow)
            {
                IsShuttingDown = true;
                SafeTry(() => MainTimer.Enabled = false);
                SafeTry(() => UDPaog?.Stop());
                SafeTry(() => GpsListener?.Stop());
                SafeTry(() => GpsSerial?.Stop());
                SafeTry(() => UDPmodule?.Stop());
                SafeTry(() => CanModule?.Stop());
                if (Properties.Settings.Default.ResumeJobOnStart && Collector?.ActiveJobId > 0)
                    SafeTry(() => Collector?.SuspendJob());
                else
                    SafeTry(() => Collector?.StopJob());
                SafeTry(() => Database?.Close());
                SafeTry(() => DiagLog?.Stop());
                // Final flush of the cal run, so a clean exit loses at most nothing
                // rather than up to one autosave interval.
                SafeTry(() => SaveCalRunState());
                SafeTry(() => SafeEvent.Raise(AppExit));
                SafeTry(() => LogRunTime());
            }
            return allow;
        }

        // ── Calibration run persistence ───────────────────────────────────────
        //
        // A cal run is stopped and then left standing until the cart crosses a
        // scale, which can be hours and can span a shutdown. Held only in
        // clsYieldCalculator it died with the process, silently: the operator came
        // back with a weigh ticket to a screen that had forgotten the run. These
        // two mirror it into user settings.
        //
        // Settings rather than the database because the run belongs to the
        // installation, not to a job — it survives job changes and exists before
        // any job has been started.

        private const string CalRunTimeFormat = "o";   // round-trip, culture-invariant

        private static void SaveCalRunState()
        {
            try
            {
                if (Yield == null) return;
                var s = Properties.Settings.Default;
                s.CalRunKg          = Yield.CalRunKg;
                s.CalRunActive      = Yield.IsCalRunActive;
                s.CalRunInterrupted = Yield.CalRunInterrupted;
                s.CalRunProfileId   = Yield.CalRunProfileId;
                s.CalRunCropId      = Yield.CalRunCropId;
                s.CalRunStartedUtc  = Yield.CalRunStartedUtc?.ToString(CalRunTimeFormat,
                                          System.Globalization.CultureInfo.InvariantCulture) ?? "";

                // "Good as at" rather than strictly the stop time: the stop time once
                // stopped, the autosave time while still running. An interrupted run
                // then carries an honest timestamp instead of a blank, which is the
                // whole basis for deciding whether to trust its total.
                DateTime? asAt = Yield.CalRunStoppedUtc
                                 ?? (Yield.IsCalRunActive ? DateTime.UtcNow : (DateTime?)null);
                s.CalRunStoppedUtc = asAt?.ToString(CalRunTimeFormat,
                                          System.Globalization.CultureInfo.InvariantCulture) ?? "";
                s.Save();
            }
            catch (Exception ex)
            {
                // Never let a settings write take down the GPS tick that triggered it.
                Props.WriteErrorLog("SaveCalRunState " + ex.Message);
            }
        }

        private static void RestoreCalRunState()
        {
            try
            {
                var s = Properties.Settings.Default;
                if (s.CalRunBushels > 0)    // saved in bushels, up to 1.1.1
                {
                    s.CalRunKg      = s.CalRunBushels * Props.CropTestWeight(s.CalRunCropId) * Props.KgPerLb;
                    s.CalRunBushels = 0;
                    s.Save();
                }
                if (s.CalRunKg <= 0) return;

                Yield.RestoreCalRun(
                    s.CalRunKg,
                    s.CalRunActive,
                    s.CalRunInterrupted,
                    s.CalRunProfileId,
                    s.CalRunCropId,
                    ParseCalRunTime(s.CalRunStartedUtc),
                    ParseCalRunTime(s.CalRunStoppedUtc));

                if (s.CalRunActive)
                    Props.WriteErrorLog(
                        $"CalRun restored INTERRUPTED: kg={s.CalRunKg:F2} " +
                        $"profileId={s.CalRunProfileId} cropId={s.CalRunCropId} " +
                        $"started={s.CalRunStartedUtc} lastSave={s.CalRunStoppedUtc}");
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("RestoreCalRunState " + ex.Message);
            }
        }

        private static DateTime? ParseCalRunTime(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return DateTime.TryParse(value,
                       System.Globalization.CultureInfo.InvariantCulture,
                       System.Globalization.DateTimeStyles.RoundtripKind,
                       out DateTime dt)
                   ? dt : (DateTime?)null;
        }

        public static void RequestUserExit()
        {
            if (ModuleConnected)
            {
                if (!frmMsgBox.Ask(MainForm, Lang.lgConfirmExit, Lang.lgExit)) return;
            }
            IsUserExitRequested = true;
            Application.Exit();
        }

        public static void RequestRestart(string language = null)
        {
            IsRestarting = true;
            // Pass language + restarted flag as args so:
            //   1. Language is received directly (bypasses any settings version-path mismatch)
            //   2. The new copy waits for this one to close (see clsSingleInstance)
            // Start AFTER ApplicationExit so UDP ports are released before new instance binds them.
            string args = "--restarted" + (language != null ? $" --lang={language}" : "");
            Application.ApplicationExit += (s, ev) =>
                System.Diagnostics.Process.Start(Application.ExecutablePath, args);
            Application.Exit();
        }

        /// <summary>Puts the saved GPS source into effect, at start-up and from the Comm page.</summary>
        public static void ApplyGpsSource()
        {
            var s = Properties.Settings.Default;
            GPS.IsSerial = s.GpsSource == "Serial";
            if (GPS.IsSerial) GpsSerial.Start(s.GpsPort, s.GpsBaud);
            else GpsSerial.Stop();
        }

        public static void RaiseColorChanged() => SafeEvent.Raise(ColorChanged);
        public static void RaiseJobStateChanged()   => SafeEvent.Raise(JobStateChanged);
        public static void RaiseOtherField()        => SafeEvent.Raise(OtherField);
        public static void RaiseFieldListChanged()   => SafeEvent.Raise(FieldListChanged);
        public static void RaiseCropListChanged()    => SafeEvent.Raise(CropListChanged);
        public static void RaiseHeaderListChanged()  => SafeEvent.Raise(HeaderListChanged);
        public static void RaiseProfileListChanged() => SafeEvent.Raise(ProfileListChanged);
        public static void RaiseGpsUpdated() => SafeEvent.Raise(GpsUpdated);

        public static void LoadJobConfig(int profileId, int cropId, int headerId)
        {
            ActiveProfileId = profileId;
            ActiveCropId    = cropId;
            ActiveHeaderId  = headerId;

            if (Database == null || Yield == null) return;

            foreach (var c in Database.Crops.GetAll())
            {
                if (c.id != cropId) continue;
                Yield.TestWeightLbsBu = c.testWeight;
                ActiveMoistureOffset  = c.moistureOffset;
                ActiveMoistScale      = c.moistScale > 0 ? c.moistScale : 0.001;
                break;
            }

            foreach (var h in Database.Headers.GetAll())
            {
                if (h.id != headerId) continue;
                Yield.HeaderWidthM     = h.widthM;
                Yield.HeaderFwdOffsetM = h.fwdOffsetM;
                break;
            }

            foreach (var p in Database.Profiles.GetAll())
            {
                if (p.id != profileId) continue;
                ActiveTempOffset  = p.tempOffset;
                ActiveTempScale   = p.tempScale  > 0 ? p.tempScale  : 0.0125;
                // Baseline is a property of the sensor, so it loads with the profile
                // and survives a crop change — the plate's zero point does not care
                // what is flowing over it.
                Yield.SensorBaseline = p.sensorBaseline;
                break;
            }

            if (profileId > 0 && cropId > 0)
            {
                var cal = Database.Calibrations.GetLatest(profileId, cropId);
                Yield.YieldFactor        = cal.yieldFactor;
                Yield.ProcessingDelaySec = cal.delaySec > 0
                    ? cal.delaySec
                    : Properties.Settings.Default.ProcessingDelaySec;
            }
        }

        private static void SeedDefaultData()
        {
            try
            {
                if (Database.Profiles.GetAll().Count == 0)
                    Database.Profiles.Create(Lang.lgDefaultProfile, Lang.lgDefaultCombine);

                if (Database.Crops.GetAll().Count == 0)
                {
                    // Test weight is the statutory bushel weight in lb/bu — a fixed
                    // conversion constant per crop, not a measured density. Moisture
                    // values are the CGC straight-grade "dry" thresholds (Sorghum is
                    // not CGC-graded; 14.0 is the US No.2 limit).
                    Database.Crops.Create(Lang.lgCropBarley,   "Cereal",  48.0, 14.8, 14.8);
                    Database.Crops.Create(Lang.lgCropCanola,   "OilSeed", 50.0, 10.0, 10.0);
                    Database.Crops.Create(Lang.lgCropCorn,     "Corn",    56.0, 15.5, 15.5);
                    Database.Crops.Create(Lang.lgCropFlax,     "OilSeed", 56.0, 10.0, 10.0);
                    Database.Crops.Create(Lang.lgCropLentils,  "Pulse",   60.0, 14.0, 14.0);
                    Database.Crops.Create(Lang.lgCropOats,     "Cereal",  34.0, 14.0, 14.0);
                    Database.Crops.Create(Lang.lgCropPeas,     "Pulse",   60.0, 16.0, 16.0);
                    Database.Crops.Create(Lang.lgCropSorghum,  "Cereal",  56.0, 14.0, 14.0);
                    Database.Crops.Create(Lang.lgCropSoybeans, "OilSeed", 60.0, 14.0, 14.0);
                    Database.Crops.Create(Lang.lgCropWheat,    "Cereal",  60.0, 14.5, 14.5);
                }

                if (Database.Headers.GetAll().Count == 0)
                    Database.Headers.Create(Lang.lgDefaultHeader, "Draper", 9.144);

                // Set active to first available so yield calc has reasonable defaults
                var profiles = Database.Profiles.GetAll();
                var crops    = Database.Crops.GetAll();
                var headers  = Database.Headers.GetAll();

                if (profiles.Count > 0) ActiveProfileId = profiles[0].id;
                if (crops.Count    > 0) ActiveCropId    = crops[0].id;
                if (headers.Count  > 0) ActiveHeaderId  = headers[0].id;

                // Imported jobs bring other combines' profiles, and those can come first by
                // name. Start with what this combine used last.
                var imported = Database.Profiles.ImportedIds();
                foreach (var p in profiles)
                    if (!imported.Contains(p.id)) { ActiveProfileId = p.id; break; }
                foreach (var j in Database.Jobs.GetAll())       // newest first
                {
                    if (j.imported || imported.Contains(j.profileId)) continue;
                    if (j.profileId > 0) ActiveProfileId = j.profileId;
                    if (j.cropId    > 0) ActiveCropId    = j.cropId;
                    if (j.headerId  > 0) ActiveHeaderId  = j.headerId;
                    break;
                }

                if (ActiveCropId > 0 && ActiveHeaderId > 0)
                    LoadJobConfig(ActiveProfileId, ActiveCropId, ActiveHeaderId);
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("Core/SeedDefaultData: " + ex.Message);
            }
        }

        private static void TryResumeLastJob()
        {
            try
            {
                bool resumed = false;
                foreach (var j in Database.Jobs.GetAll())
                {
                    if (j.status != "Active") continue;

                    if (!resumed && Properties.Settings.Default.ResumeJobOnStart)
                    {
                        int profileId = j.profileId > 0 ? j.profileId : ActiveProfileId;
                        int cropId    = j.cropId    > 0 ? j.cropId    : ActiveCropId;
                        int headerId  = j.headerId  > 0 ? j.headerId  : ActiveHeaderId;
                        LoadJobConfig(profileId, cropId, headerId);
                        Collector.LoadJob(j.id, j.name, j.ha, j.kg);
                        RaiseJobStateChanged();
                        resumed = true;
                    }
                    else
                    {
                        // Close any extra stale active jobs
                        Database.Jobs.Close(j.id);
                    }
                }
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("Core/TryResumeLastJob: " + ex.Message);
            }
        }

        public static int UseCanComm(bool enable)
        {
            if (enable)
            {
                bool ok = CanModule.Start(Props.CurrentCanDriver, Props.CanPort);
                Props.CanEnabled = ok;
                if (!ok)
                    Props.ShowMessage(Lang.lgCanFailed, "", 5000, true);
                return ok ? 1 : 2;
            }
            else
            {
                CanModule?.Stop();
                Props.CanEnabled = false;
                return 0;
            }
        }

        private static void MainTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            SafeEvent.Raise(UpdateDisplay);
        }

        private static void LogRunTime()
        {
            Props.WriteActivityLog("Stopped");
            string mes = "Run time (hours): " +
                ((DateTime.Now - cStartTime).TotalSeconds / 3600.0).ToString("N1");
            Props.WriteActivityLog(mes);
        }

        private static void SafeTry(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                try { Props.WriteActivityLog("Shutdown error: " + ex.Message); }
                catch { }
            }
        }
    }

    // ── SafeEvent ─────────────────────────────────────────────────────────────
    public static class SafeEvent
    {
        public static void Raise(EventHandler evt, EventArgs args = null, object sender = null)
        {
            if (evt == null) return;
            if (args == null) args = EventArgs.Empty;
            if (sender == null) sender = typeof(Core);

            foreach (EventHandler handler in evt.GetInvocationList())
                InvokeHandler(handler, sender, args);
        }

        private static void InvokeHandler(EventHandler handler, object sender, EventArgs args)
        {
            if (handler.Target is System.Windows.Forms.Control ctrl)
            {
                if (ctrl.IsDisposed || ctrl.Disposing || !ctrl.IsHandleCreated) return;
                if (ctrl.InvokeRequired)
                    ctrl.BeginInvoke(new Action(() => handler(sender, args)));
                else
                    handler(sender, args);
            }
            else
            {
                handler(sender, args);
            }
        }
    }

    // ── FormManager ───────────────────────────────────────────────────────────
    public static class FormManager
    {
        private static readonly System.Collections.Generic.Dictionary<string, Form> forms
            = new System.Collections.Generic.Dictionary<string, Form>();

        public static void ShowForm(Form frm)
        {
            string key = frm.GetType().FullName;
            var main = Core.MainForm;
            if (main == null || main.IsDisposed || !main.IsHandleCreated) return;

            if (main.InvokeRequired)
            {
                main.BeginInvoke((Action)(() => ShowForm(frm)));
                return;
            }

            if (forms.TryGetValue(key, out Form existing) && !existing.IsDisposed)
            {
                existing.BringToFront();
                frm.Dispose();
                return;
            }

            forms[key] = frm;
            frm.FormClosed += (s, e) => forms.Remove(key);
            frm.Show();
        }

        /// <summary>
        /// Call when the units change. These pages show values in the units they were
        /// opened with but save them in the current ones, so a page left open would store
        /// a wrong number.
        /// </summary>
        public static void CloseUnitPages()
        {
            var pages = new[] { typeof(frmMenuCrops), typeof(frmMenuHeaders), typeof(frmMenuCalibrate),
                                typeof(frmMenuJobs), typeof(frmJobReport) };
            foreach (Type page in pages)
            {
                if (forms.TryGetValue(page.FullName, out Form open) && !open.IsDisposed) open.Close();
            }
        }
    }
}
