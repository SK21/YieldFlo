using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using YieldFlo.Language;

namespace YieldFlo.Classes
{
    public enum CanDriver { SLCAN, InnoMaker, PCAN }

    public static class Props
    {
        public static readonly string AppName = "YieldFlo";
        public static readonly string AppVersion = "1.1.1";
        public static readonly string AppDate = "24-Dec-2026";

        private static string cApplicationFolder;
        private static string cDataFolder;
        private static string cLogsFolder;
        private static string cExportFolder;
        private static bool cCanEnabled = false;
        private static CanDriver cCurrentCanDriver = CanDriver.SLCAN;
        private static string cCanPort = "";

        public static bool CanEnabled
        {
            get { return cCanEnabled; }
            set { cCanEnabled = value; }
        }

        public static string Version { get { return AppVersion; } }

        public static CanDriver CurrentCanDriver
        {
            get { return cCurrentCanDriver; }
            set { cCurrentCanDriver = value; }
        }

        public static string CanPort
        {
            get { return cCanPort; }
            set { cCanPort = value; }
        }

        // ── Units ─────────────────────────────────────────────────────────────
        // Internal values are always imperial (acres, bu, bu/ac).
        // Test weight has a single source of truth — Core.Yield.TestWeightLbsBu,
        // set from the active crop. This kg/bu view is derived from it so the two
        // can never disagree (a stored second copy once drifted out of sync and
        // skewed mass display and calibration). Falls back to the wheat default
        // when the calculator is not yet constructed during early startup.
        public static double TestWeightKgPerBu => (Core.Yield?.TestWeightLbsBu ?? 60.0) * 0.453592;

        public static bool IsMetric => Properties.Settings.Default.Units == "Metric";
        public static string AreaUnit => IsMetric ? Lang.lgUnitHa : "ac";
        public static string MassUnit => IsMetric ? Lang.lgUnitT : "bu";
        public static string RateUnit => IsMetric ? Lang.lgUnitTHa : "bu/ac";
        public static string SpeedUnit => IsMetric ? Lang.lgUnitKmh : "mph";

        public static string TestWeightUnit => IsMetric ? Lang.lgUnitKgHl : "lb/bu";
        public static string LengthUnit => IsMetric ? Lang.lgUnitM : "ft";
        public static string WeightUnit => IsMetric ? Lang.lgUnitKg : "lbs";

        // Which unit an imperial operator TYPES a weighed calibration amount in.
        // Display is unaffected — the measured readouts already show bushels with
        // pounds alongside — this is only about what the entry box expects, because
        // a weigh ticket arrives in whichever unit its scale happened to use and
        // converting by hand at the keypad is where mistakes get made.
        //
        // Metric entry stays kg, so this is meaningless there.
        public static bool EntryInBushels =>
            !IsMetric && Properties.Settings.Default.ImperialMassUnit == "bu";

        /// <summary>Unit shown on the calibration entry boxes.</summary>
        public static string EntryMassUnit => IsMetric ? "kg" : (EntryInBushels ? "bu" : "lbs");

        // Grain test weight (specific / hectolitre weight) is stored internally
        // as lb/bu (US Winchester bushel = 35.239 L). Metric users work in kg/hL,
        // the standard European/Canadian grain unit: 1 lb/bu = 1.287184 kg/hL.
        //
        // KNOWN LIMITATION. In bu/ac mode this field is the *statutory* bushel
        // weight — a fixed per-crop constant (wheat 60, barley 48, oats 34) that
        // makes bu/ac match what the elevator pays on, since grain sells by mass
        // and converts back at 60. In t/ha mode the same stored value could be
        // entered as a *measured density* off a receipt, up to 1.1.0; now it is hidden. Those are different quantities
        // sharing a column.
        //
        // It is harmless as long as the user stays in one mode: in t/ha the value
        // cancels out entirely (Calculate() divides by it, DisplayRate multiplies
        // it back), so nothing a metric user sees depends on it. A user who enters
        // kg/hL and then switches to bu/ac gets kg/hL ÷ 1.287184 as the divisor
        // instead of the statutory figure — roughly ±5% for wheat, corn, canola
        // and barley, but up to ~25% for oats, whose statutory 34 lb/bu sits well
        // below any real oat density. Accepted: that user is rare (Canada is the
        // only market where kg/hL receipts and bushel usage overlap) and the
        // "Bushel Wt" label makes a wrong stored value visible on the way out.
        //
        // Note this conversion also cannot reproduce the CGC chart's own lb/bu
        // columns: their kg/hL is a compaction-adjusted regression while their
        // lb/Winchester bu is pure arithmetic, so applying an arithmetic constant
        // to their kg/hL lands between the two and matches neither.
        private const double KgHlPerLbBu = 1.287184;
        public static double DisplayTestWeight(double lbBu) => IsMetric ? lbBu * KgHlPerLbBu : lbBu;
        public static double TestWeightToLbBu(double displayTw) => IsMetric ? displayTw / KgHlPerLbBu : displayTw;

        public static double DisplayArea(double acres) => IsMetric ? acres * 0.404686 : acres;
        // For a saved job, pass its own crop's test weight (CropTestWeight): the bushels were
        // made with that one, not the active crop's. 0 = the active crop.
        public static double DisplayMass(double bushels, double testWeightLbBu = 0) =>
            IsMetric ? bushels * KgPerBu(testWeightLbBu) / 1000.0 : bushels;
        public static double DisplayRate(double buPerAc, double testWeightLbBu = 0) =>
            IsMetric ? buPerAc * KgPerBu(testWeightLbBu) / 1000.0 / 0.404686 : buPerAc;

        private static double KgPerBu(double testWeightLbBu) =>
            testWeightLbBu > 0 ? testWeightLbBu * 0.453592 : TestWeightKgPerBu;

        /// <summary>A crop's test weight in lb/bu, or 0 if there is no such crop.</summary>
        public static double CropTestWeight(int cropId)
        {
            foreach (var c in Core.Database.Crops.GetAll())
                if (c.id == cropId) return c.testWeight;
            return 0;
        }

        public static double DisplaySpeed(double kmh) => IsMetric ? kmh : kmh * 0.621371;

        public static string ApplicationFolder { get { return cApplicationFolder; } }
        public static string DataFolder { get { return cDataFolder; } }
        public static string LogsFolder { get { return cLogsFolder; } }
        public static string ExportFolder { get { return cExportFolder; } }

        public static void CheckFolders()
        {
            cApplicationFolder = AppDomain.CurrentDomain.BaseDirectory;
            cDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                AppName);
            cLogsFolder = Path.Combine(cDataFolder, "Logs");
            cExportFolder = Path.Combine(cDataFolder, "Exports");

            Directory.CreateDirectory(cDataFolder);
            Directory.CreateDirectory(cLogsFolder);
            Directory.CreateDirectory(cExportFolder);
        }

        public static void WriteErrorLog(string message)
        {
            try
            {
                string path = Path.Combine(cLogsFolder ?? AppDomain.CurrentDomain.BaseDirectory, "Errors.log");
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}");
            }
            catch { }
        }

        public static void WriteActivityLog(string message, bool newFile = false)
        {
            try
            {
                string path = Path.Combine(cLogsFolder ?? AppDomain.CurrentDomain.BaseDirectory, "Activity.log");
                if (newFile && File.Exists(path))
                    File.Delete(path);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}");
            }
            catch { }
        }

        public static void WriteLog(string fileName, string content, bool append = true, bool newFile = false)
        {
            try
            {
                string path = Path.Combine(cLogsFolder ?? AppDomain.CurrentDomain.BaseDirectory, fileName);
                if (newFile && File.Exists(path))
                    File.Delete(path);
                if (append)
                    File.AppendAllText(path, content);
                else
                    File.WriteAllText(path, content);
            }
            catch { }
        }

        public static void SaveFormLocation(Form frm)
        {
            try
            {
                Properties.Settings.Default[$"Form_{frm.Name}_X"] = frm.Location.X;
                Properties.Settings.Default[$"Form_{frm.Name}_Y"] = frm.Location.Y;
                Properties.Settings.Default.Save();
            }
            catch { }
        }

        public static void LoadFormLocation(Form frm)
        {
            try
            {
                object x = Properties.Settings.Default[$"Form_{frm.Name}_X"];
                object y = Properties.Settings.Default[$"Form_{frm.Name}_Y"];
                if (x != null && y != null)
                {
                    int px = Convert.ToInt32(x);
                    int py = Convert.ToInt32(y);
                    Rectangle screen = Screen.GetWorkingArea(frm);
                    if (screen.Contains(px, py))
                        frm.Location = new Point(px, py);
                }
            }
            catch { }
        }

        public static void ShowMessage(string message, string title = "Info", int durationMs = 3000, bool isError = false, bool topMost = false)
        {
            try
            {
                if (Core.MainForm == null || Core.MainForm.IsDisposed) return;

                if (isError)
                    System.Media.SystemSounds.Exclamation.Play();

                Core.MainForm.BeginInvoke((Action)(() =>
                {
                    Core.MainForm.ShowStatusMessage(message, isError);
                }));
            }
            catch { }
        }

        public static void ApplyTheme(Control control)
        {
            control.BackColor = Properties.Settings.Default.MainBackColour;
            control.ForeColor = Properties.Settings.Default.MainForeColour;
            foreach (Control child in control.Controls)
                ApplyTheme(child);
        }
    }
}
