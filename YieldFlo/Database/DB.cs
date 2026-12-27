using System.Data.SQLite;
using System;
using System.Globalization;
using System.IO;
using YieldFlo.Classes;
using YieldFlo.Language;

namespace YieldFlo.Database
{
    /// <summary>
    /// SQLite database wrapper. Creates and migrates all tables on first run.
    /// </summary>
    public class DB
    {
        private readonly string _connectionString;
        private readonly string _dbPath;

        public JobRepo Jobs { get; private set; }
        public YieldDataRepo YieldData { get; private set; }
        public ProfileRepo Profiles { get; private set; }
        public CropRepo Crops { get; private set; }
        public HeaderRepo Headers { get; private set; }
        public FieldRepo Fields { get; private set; }
        public CalibrationRepo Calibrations { get; private set; }

        /// <summary>
        /// Set for the temporary copy an import works on. It is thrown away, so converting
        /// it to metric does not need a copy of its own.
        /// </summary>
        public bool IsTempCopy { get; set; }

        public string FilePath => _dbPath;

        public DB(string dbPath)
        {
            _dbPath = dbPath;
            _connectionString = $"Data Source={dbPath};Foreign Keys=True;";
        }

        public void Initialize()
        {
            try
            {
                using var conn = OpenConnection();
                CreateTables(conn);
                MigrateSchema(conn);
                ConvertToMetric(conn);

                Jobs = new JobRepo(_connectionString);
                YieldData = new YieldDataRepo(_connectionString);
                Profiles = new ProfileRepo(_connectionString);
                Crops = new CropRepo(_connectionString);
                Headers = new HeaderRepo(_connectionString);
                Fields = new FieldRepo(_connectionString);
                Calibrations = new CalibrationRepo(_connectionString);
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("DB/Initialize: " + ex.Message);
                throw;
            }
        }

        public SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            return conn;
        }

        public void Close()
        {
            SQLiteConnection.ClearAllPools();
        }

        private void CreateTables(SQLiteConnection conn)
        {
            string sql = @"
PRAGMA journal_mode=WAL;
PRAGMA foreign_keys=ON;

CREATE TABLE IF NOT EXISTS profiles (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT    NOT NULL,
    combine_id  TEXT    NOT NULL DEFAULT '',
    created_at  TEXT    NOT NULL DEFAULT (datetime('now')),
    sensor_baseline REAL    NOT NULL DEFAULT 0,
    baseline_set_at  TEXT
);

CREATE TABLE IF NOT EXISTS crops (
    id               INTEGER PRIMARY KEY AUTOINCREMENT,
    name             TEXT    NOT NULL,
    category         TEXT    NOT NULL DEFAULT 'Cereal',
    test_weight      REAL    NOT NULL DEFAULT 60.0,
    market_moisture  REAL    NOT NULL DEFAULT 14.0,
    dry_moisture     REAL    NOT NULL DEFAULT 14.0
);

CREATE TABLE IF NOT EXISTS headers (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT    NOT NULL,
    header_type TEXT    NOT NULL DEFAULT 'Draper',
    cut_width   REAL    NOT NULL DEFAULT 9.144,
    fwd_offset  REAL    NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS fields (
    id       INTEGER PRIMARY KEY AUTOINCREMENT,
    name     TEXT NOT NULL,
    boundary TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS jobs (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    profile_id   INTEGER REFERENCES profiles(id),
    field_id     INTEGER REFERENCES fields(id),
    crop_id      INTEGER REFERENCES crops(id),
    header_id    INTEGER REFERENCES headers(id),
    name         TEXT    NOT NULL,
    started_at   TEXT    NOT NULL DEFAULT (datetime('now')),
    ended_at     TEXT,
    status       TEXT    NOT NULL DEFAULT 'Active',
    total_ha     REAL    NOT NULL DEFAULT 0,
    total_kg     REAL    NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS calibrations (
    id                   INTEGER PRIMARY KEY AUTOINCREMENT,
    profile_id           INTEGER REFERENCES profiles(id),
    crop_id              INTEGER REFERENCES crops(id),
    sensor_baseline      REAL    NOT NULL DEFAULT 0,
    yield_factor         REAL    NOT NULL DEFAULT 1,
    processing_delay_sec INTEGER NOT NULL DEFAULT 10,
    calibrated_at        TEXT    NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS yield_data (
    id                 INTEGER PRIMARY KEY AUTOINCREMENT,
    job_id             INTEGER NOT NULL REFERENCES jobs(id),
    timestamp          TEXT    NOT NULL,
    latitude           REAL    NOT NULL DEFAULT 0,
    longitude          REAL    NOT NULL DEFAULT 0,
    elevation          REAL    NOT NULL DEFAULT 0,
    speed              REAL    NOT NULL DEFAULT 0,
    heading            REAL    NOT NULL DEFAULT 0,
    yield_kg_ha        REAL    NOT NULL DEFAULT 0,
    moisture           REAL    NOT NULL DEFAULT 0,
    ha_accumulated     REAL    NOT NULL DEFAULT 0,
    sensor1_raw        REAL    NOT NULL DEFAULT 0,
    sensor2_raw        REAL    NOT NULL DEFAULT 0,
    rpm                INTEGER NOT NULL DEFAULT 0,
    paddle_hz          INTEGER NOT NULL DEFAULT -1,
    min_cycle_ms       INTEGER NOT NULL DEFAULT -1,
    gate_rejects       INTEGER NOT NULL DEFAULT -1
);

CREATE INDEX IF NOT EXISTS idx_yield_data_job ON yield_data(job_id);

CREATE TABLE IF NOT EXISTS job_groups (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS import_rejected (
    job_key     TEXT PRIMARY KEY
);
";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Up to 1.1.1 yield was stored in bushels and acres. Converts such a database to kg
        /// and hectares, once: the new column names are the mark that it is done, and they
        /// stop an older YieldFlo from reading kg as bushels. All or nothing, and a copy of
        /// the database is made first.
        /// </summary>
        private void ConvertToMetric(SQLiteConnection conn)
        {
            using (var cmd = new SQLiteCommand(
                "SELECT COUNT(*) FROM pragma_table_info('jobs') WHERE name='total_volume'", conn))
                if (Convert.ToInt32(cmd.ExecuteScalar()) == 0) return;

            string backup = Path.Combine(Path.GetDirectoryName(_dbPath),
                Path.GetFileNameWithoutExtension(_dbPath) + " before metric "
                + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".db");
            try
            {
                // Not a file copy: recent rows can still be in the -wal file.
                if (!IsTempCopy)
                using (var dest = new SQLiteConnection($"Data Source={backup};"))
                {
                    dest.Open();
                    conn.BackupDatabase(dest, "main", "main", -1, null, 0);
                }

                // The bushels were made with the job's crop. A job without one gets 60 lb/bu,
                // the same as Props.CropTestWeight uses to show it.
                string kgPerBu = "(COALESCE((SELECT c.test_weight FROM crops c "
                    + "WHERE c.id = jobs.crop_id AND c.test_weight > 0), 60.0) * "
                    + Props.KgPerLb.ToString(CultureInfo.InvariantCulture) + ")";
                string haPerAc = Props.HaPerAcre.ToString(CultureInfo.InvariantCulture);

                using (var tx = conn.BeginTransaction())
                {
                    using (var cmd = new SQLiteCommand($@"
UPDATE yield_data SET
    yield_rate = yield_rate * COALESCE((SELECT {kgPerBu} FROM jobs WHERE jobs.id = yield_data.job_id),
                                       60.0 * {Props.KgPerLb.ToString(CultureInfo.InvariantCulture)}) / {haPerAc},
    acres_accumulated = acres_accumulated * {haPerAc};
UPDATE jobs SET total_volume = total_volume * {kgPerBu}, total_acres = total_acres * {haPerAc};
ALTER TABLE yield_data RENAME COLUMN yield_rate TO yield_kg_ha;
ALTER TABLE yield_data RENAME COLUMN acres_accumulated TO ha_accumulated;
ALTER TABLE jobs RENAME COLUMN total_acres TO total_ha;
ALTER TABLE jobs RENAME COLUMN total_volume TO total_kg;", conn, tx))
                        cmd.ExecuteNonQuery();
                    tx.Commit();
                }
            }
            catch (Exception ex)
            {
                // Nothing was converted, so the copy is no use, and one per try would pile up.
                try { File.Delete(backup); } catch { }
                throw new Exception(Lang.lgMetricConvertFailed + " " + ex.Message, ex);
            }
            if (!IsTempCopy) Props.WriteActivityLog("Data converted to metric. Copy of the old data: " + backup);
        }

        private void MigrateSchema(SQLiteConnection conn)
        {
            // Add columns introduced after initial release — harmless if they already exist.
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE crops ADD COLUMN moisture_offset REAL NOT NULL DEFAULT 0;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE profiles ADD COLUMN temp_offset REAL NOT NULL DEFAULT 0;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE profiles ADD COLUMN temp_scale REAL NOT NULL DEFAULT 0.0125;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE profiles ADD COLUMN moist_scale REAL NOT NULL DEFAULT 0.001;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE headers ADD COLUMN fwd_offset REAL NOT NULL DEFAULT 0;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE jobs ADD COLUMN notes TEXT NOT NULL DEFAULT '';", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE yield_data ADD COLUMN rpm INTEGER NOT NULL DEFAULT 0;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE yield_data ADD COLUMN paddle_hz INTEGER NOT NULL DEFAULT -1;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE yield_data ADD COLUMN min_cycle_ms INTEGER NOT NULL DEFAULT -1;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }
            try
            {
                using var cmd = new SQLiteCommand(
                    "ALTER TABLE yield_data ADD COLUMN gate_rejects INTEGER NOT NULL DEFAULT -1;", conn);
                cmd.ExecuteNonQuery();
            }
            catch { }

            // Imported from another database (see JobImporter). A job's import_sig is what the
            // job looked like in the other database when it was imported; empty = recorded here.
            foreach (string col in new[] {
                "jobs ADD COLUMN import_sig TEXT NOT NULL DEFAULT ''",
                "profiles ADD COLUMN imported INTEGER NOT NULL DEFAULT 0",
                "calibrations ADD COLUMN imported INTEGER NOT NULL DEFAULT 0" })
            {
                try
                {
                    using var cmd = new SQLiteCommand("ALTER TABLE " + col + ";", conn);
                    cmd.ExecuteNonQuery();
                }
                catch { }
            }

            // Moisture scale moved from profiles to crops, 1.3.0: crops respond differently. Every
            // crop starts with the scale in use, the one of the combine of the latest job.
            using (var check = new SQLiteCommand(
                "SELECT COUNT(*) FROM pragma_table_info('crops') WHERE name='moist_scale';", conn))
            {
                if (Convert.ToInt32(check.ExecuteScalar()) == 0)
                {
                    using var tx = conn.BeginTransaction();
                    using (var cmd = new SQLiteCommand(@"
ALTER TABLE crops ADD COLUMN moist_scale REAL NOT NULL DEFAULT 0.001;
UPDATE crops SET moist_scale = COALESCE(
    (SELECT p.moist_scale FROM jobs j JOIN profiles p ON p.id = j.profile_id
     WHERE p.imported = 0 ORDER BY j.id DESC LIMIT 1),
    (SELECT moist_scale FROM profiles WHERE imported = 0 ORDER BY id LIMIT 1), 0.001);", conn, tx))
                        cmd.ExecuteNonQuery();
                    tx.Commit();
                }
            }

            // Scale weights (see frmScaleWeights). scale_kg is what the scale said, 0 = none, and
            // scale_use its tick. cal_factor and cal_baseline are the job's own calibration once
            // it has been corrected, 0 = it uses the one of its harvest.
            foreach (string col in new[] {
                "scale_kg REAL NOT NULL DEFAULT 0",
                "scale_use INTEGER NOT NULL DEFAULT 1",
                "cal_factor REAL NOT NULL DEFAULT 0",
                "cal_baseline REAL NOT NULL DEFAULT 0",
                "split_from INTEGER NOT NULL DEFAULT 0",        // the job this was a part of, see JobSplitter
                "group_id INTEGER NOT NULL DEFAULT 0" })        // see JobGroups
            {
                try
                {
                    using var cmd = new SQLiteCommand("ALTER TABLE jobs ADD COLUMN " + col + ";", conn);
                    cmd.ExecuteNonQuery();
                }
                catch { }
            }

            // Sensor baseline moved from calibrations (per profile+crop) to profiles
            // (per machine): it is the sensor's zero point and does not depend on the
            // crop flowing over the plate. The backfill sits inside the same try as
            // the ALTER, so it runs exactly once — on the release that adds the
            // column — and never overwrites a baseline set since.
            //
            // Each profile is seeded from its most recent calibration row: that row is
            // where the live baseline was coming from before this change, and its date
            // is genuinely when that value was last written.
            try
            {
                using (var cmd = new SQLiteCommand(
                    "ALTER TABLE profiles ADD COLUMN sensor_baseline REAL NOT NULL DEFAULT 0;", conn))
                    cmd.ExecuteNonQuery();
                using (var cmd = new SQLiteCommand(
                    "ALTER TABLE profiles ADD COLUMN baseline_set_at TEXT;", conn))
                    cmd.ExecuteNonQuery();
                using (var cmd = new SQLiteCommand(@"
UPDATE profiles SET
    sensor_baseline = COALESCE((SELECT c.sensor_baseline FROM calibrations c
                                WHERE c.profile_id = profiles.id
                                ORDER BY c.id DESC LIMIT 1), 0),
    baseline_set_at =           (SELECT c.calibrated_at   FROM calibrations c
                                WHERE c.profile_id = profiles.id
                                ORDER BY c.id DESC LIMIT 1);", conn))
                    cmd.ExecuteNonQuery();
            }
            catch { }
        }
    }
}
