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
        public static readonly string AppVersion = "1.2.0";
        public static readonly string AppDate = "26-Dec-2026";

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
        // Internal values are always metric (ha, kg, kg/ha), and so is the database.
        // Bushels are only a way of showing kg: kg / the crop's bushel weight. That is the
        // *statutory* weight, a fixed per-crop constant (wheat 60, barley 48, oats 34) that
        // makes bu/ac match what the elevator pays on. Metric never uses it.
        public const double KgPerLb   = 0.453592;
        public const double HaPerAcre = 0.404686;

        public static bool IsMetric => Properties.Settings.Default.Units == "Metric";
        public static string AreaUnit => IsMetric ? Lang.lgUnitHa : "ac";
        public static string MassUnit => IsMetric ? Lang.lgUnitT : "bu";
        public static string RateUnit => IsMetric ? Lang.lgUnitTHa : "bu/ac";
        public static string SpeedUnit => IsMetric ? Lang.lgUnitKmh : "mph";

        public const string TestWeightUnit = "lb/bu";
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

        public static double DisplayArea(double ha) => IsMetric ? ha : ha / HaPerAcre;
        // For a saved job, pass its own crop's bushel weight (CropTestWeight).
        // 0 = the active crop's.
        public static double DisplayMass(double kg, double testWeightLbBu = 0) =>
            IsMetric ? kg / 1000.0 : kg / KgPerBu(testWeightLbBu);
        public static double DisplayRate(double kgHa, double testWeightLbBu = 0) =>
            IsMetric ? kgHa / 1000.0 : kgHa * HaPerAcre / KgPerBu(testWeightLbBu);

        public static double KgPerBu(double testWeightLbBu = 0)
        {
            double tw = testWeightLbBu > 0 ? testWeightLbBu : (Core.Yield?.TestWeightLbsBu ?? 0);
            return (tw > 0 ? tw : 60.0) * KgPerLb;
        }

        /// <summary>A crop's bushel weight in lb/bu, or 60 if there is no such crop.</summary>
        public static double CropTestWeight(int cropId)
        {
            foreach (var c in Core.Database.Crops.GetAll())
                if (c.id == cropId && c.testWeight > 0) return c.testWeight;
            return 60.0;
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
