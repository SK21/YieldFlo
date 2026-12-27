using System.Data.SQLite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using YieldFlo.Classes;
using YieldFlo.Language;

namespace YieldFlo.Database
{
    /// <summary>Imported: here from an earlier import. Existing: recorded here.</summary>
    public enum ImportState { New, Changed, Imported, Existing, Rejected, NoData }

    /// <summary>A job in the other database, as shown in the import list.</summary>
    public class ImportJob
    {
        public int SourceId;
        public int HereId = -1;         // the same job in this database, or -1
        public string Key;
        public string Signature;
        public string Name, Field, Crop, Combine;
        public string Date;             // yyyy-MM-dd, first recorded point, local
        public double TestWeight, Ha, Kg;
        public int Points;
        public ImportState State;

        /// <summary>Here already, and the same, so there is nothing to import.</summary>
        public bool IsHere => State == ImportState.Imported || State == ImportState.Existing;

        internal int ProfileId, CropId, HeaderId, FieldId;
        public string Year => Date.Length >= 4 ? Date.Substring(0, 4) : "";
    }

    /// <summary>
    /// Copies jobs from another YieldFlo database into this one. The other file is only
    /// read: everything is done on a temporary copy, which can then be converted to metric.
    /// Dispose removes the copy.
    /// </summary>
    public class JobImporter : IDisposable
    {
        private readonly string _herePath;
        private readonly string _tempFolder;
        private readonly string _tempDb;

        public List<ImportJob> Jobs { get; } = new List<ImportJob>();

        public JobImporter(string herePath, string sourcePath)
        {
            _herePath = herePath;
            _tempFolder = Path.Combine(Path.GetTempPath(), "YieldFloImport_" + Guid.NewGuid().ToString("N"));
            _tempDb = Path.Combine(_tempFolder, "import.db");
            try
            {
                Directory.CreateDirectory(_tempFolder);
                CopyShared(sourcePath, _tempDb);
                // The newest rows can still be in the -wal file.
                if (File.Exists(sourcePath + "-wal")) CopyShared(sourcePath + "-wal", _tempDb + "-wal");

                CheckIsYieldFlo();
                new DB(_tempDb) { IsTempCopy = true }.Initialize();
                Refresh();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            SQLiteConnection.ClearAllPools();
            try { if (Directory.Exists(_tempFolder)) Directory.Delete(_tempFolder, true); } catch { }
        }

        // Also works when a running YieldFlo has the file open.
        private static void CopyShared(string from, string to)
        {
            using var src = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var dst = new FileStream(to, FileMode.CreateNew);
            src.CopyTo(dst);
        }

        private void CheckIsYieldFlo()
        {
            bool ok = false;
            try
            {
                using var conn = Open(_tempDb);
                ok = Convert.ToInt32(Scalar(conn, null,
                    "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('jobs','yield_data','profiles')")) == 3;
            }
            catch (SQLiteException) { }
            if (!ok) throw new InvalidDataException(Lang.lgImportNotYieldFlo);
        }

        private static SQLiteConnection Open(string path)
        {
            var conn = new SQLiteConnection($"Data Source={path};Foreign Keys=True;");
            conn.Open();
            return conn;
        }

        private static SQLiteCommand Command(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] values)
        {
            var cmd = new SQLiteCommand(sql, conn, tx);
            for (int i = 0; i < values.Length; i++)
                cmd.Parameters.AddWithValue("@" + (i + 1), values[i] ?? DBNull.Value);
            return cmd;
        }

        private static object Scalar(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] values)
        {
            using var cmd = Command(conn, tx, sql, values);
            return cmd.ExecuteScalar();
        }

        private static void Run(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] values)
        {
            using var cmd = Command(conn, tx, sql, values);
            cmd.ExecuteNonQuery();
        }

        private static string Text(SQLiteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetValue(i).ToString();
        private static int Id(SQLiteDataReader r, int i) => r.IsDBNull(i) ? -1 : Convert.ToInt32(r.GetValue(i));
        private static bool Same(string a, string b) =>
            string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

        // A job is the same job when its first point has the same time: that is written once, to
        // 0.1 microsecond, and nothing changes it later. Jobs with no points go by when the
        // profile was created and the job started.
        private static string EmptyKey(string profileCreated, string startedAt) => "s:" + profileCreated + "|" + startedAt;

        private const string JobSql = @"
SELECT j.id, j.name, j.started_at, j.total_ha, j.total_kg, COALESCE(j.notes, ''),
       COALESCE(p.created_at, ''), COALESCE(p.name, ''), COALESCE(p.combine_id, ''),
       COALESCE(c.name, ''), COALESCE(c.test_weight, 0), COALESCE(f.name, ''),
       COALESCE(h.name, ''), COALESCE(h.cut_width, 0),
       j.profile_id, j.crop_id, j.header_id, j.field_id,
       (SELECT y.timestamp FROM yield_data y WHERE y.job_id = j.id ORDER BY y.id LIMIT 1),
       (SELECT y.timestamp FROM yield_data y WHERE y.job_id = j.id ORDER BY y.id DESC LIMIT 1),
       (SELECT COUNT(*) FROM yield_data y WHERE y.job_id = j.id),
       j.import_sig
FROM jobs j
LEFT JOIN profiles p ON p.id = j.profile_id
LEFT JOIN crops    c ON c.id = j.crop_id
LEFT JOIN fields   f ON f.id = j.field_id
LEFT JOIN headers  h ON h.id = j.header_id";

        /// <summary>Reads the other database's jobs and compares them with the ones here.</summary>
        public void Refresh()
        {
            var here = new Dictionary<string, (int id, string sig)>();
            var rejected = new HashSet<string>();
            using (var conn = Open(_herePath))
            {
                using (var cmd = Command(conn, null, JobSql))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        string key = r.IsDBNull(18) ? EmptyKey(Text(r, 6), Text(r, 2)) : "t:" + Text(r, 18);
                        here[key] = (r.GetInt32(0), Text(r, 21));
                    }
                using (var cmd = Command(conn, null, "SELECT job_key FROM import_rejected"))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) rejected.Add(r.GetString(0));
            }

            Jobs.Clear();
            using (var conn = Open(_tempDb))
            using (var cmd = Command(conn, null, JobSql))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    string emptyKey = EmptyKey(Text(r, 6), Text(r, 2));
                    var j = new ImportJob
                    {
                        SourceId   = r.GetInt32(0),
                        Name       = Text(r, 1),
                        Ha         = Convert.ToDouble(r.GetValue(3)),
                        Kg         = Convert.ToDouble(r.GetValue(4)),
                        Combine    = CombineName(Text(r, 7), Text(r, 8)),
                        Crop       = Text(r, 9),
                        TestWeight = Convert.ToDouble(r.GetValue(10)),
                        Field      = Text(r, 11),
                        ProfileId  = Id(r, 14),
                        CropId     = Id(r, 15),
                        HeaderId   = Id(r, 16),
                        FieldId    = Id(r, 17),
                        Points     = Convert.ToInt32(r.GetValue(20)),
                        Key        = r.IsDBNull(18) ? emptyKey : "t:" + Text(r, 18),
                        Date       = JobRepo.LocalDay(r.IsDBNull(18) ? Text(r, 2) : Text(r, 18)),
                    };
                    // Rounded, so converting the same bushels twice can't look like a change.
                    j.Signature = string.Join("|", j.Points.ToString(CultureInfo.InvariantCulture), Text(r, 19),
                        j.Kg.ToString("F1", CultureInfo.InvariantCulture), j.Ha.ToString("F3", CultureInfo.InvariantCulture),
                        j.Name, j.Field, j.Crop, j.TestWeight.ToString("F1", CultureInfo.InvariantCulture),
                        Text(r, 12), Convert.ToDouble(r.GetValue(13)).ToString("F2", CultureInfo.InvariantCulture), Text(r, 5));

                    // The second look-up is for a job that was imported before it had any points.
                    if (here.TryGetValue(j.Key, out var h) || here.TryGetValue(emptyKey, out h))
                    {
                        j.HereId = h.id;
                        // A job recorded here is never replaced.
                        j.State = h.sig == "" ? ImportState.Existing
                            // The other file can be a backup of this one, or another office's: there
                            // the job is an imported copy too, and has its own import_sig.
                            : Same(h.sig, j.Signature) || Same(h.sig, Text(r, 21)) ? ImportState.Imported
                            : ImportState.Changed;
                    }
                    else if (rejected.Contains(j.Key)) j.State = ImportState.Rejected;
                    else if (j.Points == 0) j.State = ImportState.NoData;
                    else j.State = ImportState.New;

                    Jobs.Add(j);
                }

            var sorted = Jobs.OrderBy(j => j.Date, StringComparer.Ordinal)
                             .ThenBy(j => j.Field, StringComparer.CurrentCultureIgnoreCase)
                             .ThenBy(j => j.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            Jobs.Clear();
            Jobs.AddRange(sorted);
        }

        /// <summary>
        /// What to call a combine. Many keep one of the two names YieldFlo starts with, which
        /// says nothing, so that one is left out.
        /// </summary>
        private static string CombineName(string profile, string combineId)
        {
            profile = profile.Trim(); combineId = combineId.Trim();
            bool noProfile = profile == "" || Same(profile, "Default") || Same(profile, Lang.lgDefaultProfile);
            bool noCombine = combineId == "" || Same(combineId, "Combine 1") || Same(combineId, Lang.lgDefaultCombine);
            if (noProfile && !noCombine) return combineId;
            if (noCombine || Same(profile, combineId)) return profile == "" ? Lang.lgDefaultProfile : profile;
            return $"{profile} ({combineId})";
        }

        /// <summary>
        /// Copies the accepted jobs here, all of them or none, and remembers the rejected ones.
        /// </summary>
        public (int added, int replaced) Import(ICollection<ImportJob> accepted, ICollection<ImportJob> rejected)
        {
            int added = 0, replaced = 0;
            using (var conn = Open(_herePath))
            {
                Run(conn, null, "ATTACH DATABASE @1 AS src", _tempDb);
                using var tx = conn.BeginTransaction();

                var profiles = new Dictionary<int, int>();
                var crops    = new Dictionary<int, int>();
                var headers  = new Dictionary<int, int>();
                var fields   = new Dictionary<int, int>();
                var calsDone = new HashSet<(int, int)>();
                var removed  = new HashSet<int>();

                foreach (var j in accepted)
                {
                    if (j.IsHere) continue;

                    int profile = Map(profiles, j.ProfileId, id => ProfileHere(conn, tx, id));
                    int crop    = Map(crops,    j.CropId,    id => CropHere(conn, tx, id));
                    int header  = Map(headers,  j.HeaderId,  id => HeaderHere(conn, tx, id));
                    int field   = Map(fields,   j.FieldId,   id => FieldHere(conn, tx, id));

                    if (profile > 0 && crop > 0 && calsDone.Add((j.ProfileId, j.CropId)))
                        CopyCalibrations(conn, tx, j.ProfileId, j.CropId, profile, crop);

                    int id2 = removed.Contains(j.HereId) ? -1 : j.HereId;
                    if (id2 > 0)
                    {
                        // The job comes back whole, so what was split off it here goes. One that
                        // is replaced itself no longer belongs to the split.
                        Run(conn, tx, "UPDATE main.jobs SET split_from=0 WHERE id=@1", id2);
                        const string parts = "WITH RECURSIVE p(id) AS (SELECT id FROM main.jobs WHERE split_from=@1 "
                            + "UNION SELECT s.id FROM main.jobs s JOIN p ON s.split_from=p.id) ";
                        var gone = Rows(conn, tx, parts + "SELECT id FROM p", id2).Select(r => Convert.ToInt32(r[0])).ToList();
                        foreach (int g in gone)
                        {
                            Run(conn, tx, "DELETE FROM main.yield_data WHERE job_id=@1", g);
                            Run(conn, tx, "DELETE FROM main.jobs WHERE id=@1", g);
                            removed.Add(g);
                        }
                        Run(conn, tx, "DELETE FROM main.yield_data WHERE job_id=@1", id2);
                        replaced++;
                    }
                    else
                    {
                        Run(conn, tx, "INSERT INTO main.jobs (name) VALUES ('')");
                        id2 = Convert.ToInt32(Scalar(conn, tx, "SELECT last_insert_rowid()"));
                        added++;
                    }

                    // Never Active: at start-up YieldFlo carries on recording into the active job.
                    Run(conn, tx, @"
UPDATE main.jobs SET group_id=CASE WHEN crop_id=@3 THEN group_id ELSE 0 END, profile_id=@2, crop_id=@3, header_id=@4, field_id=@5, import_sig=@6, status='Complete',
    (name, started_at, ended_at, total_ha, total_kg, notes) =
    (SELECT s.name, s.started_at,
            COALESCE(s.ended_at, (SELECT datetime(y.timestamp) FROM src.yield_data y WHERE y.job_id=s.id ORDER BY y.id DESC LIMIT 1), s.started_at),
            s.total_ha, s.total_kg, s.notes FROM src.jobs s WHERE s.id=@7)
WHERE id=@1", id2, DbId(profile), DbId(crop), DbId(header), DbId(field), j.Signature, j.SourceId);

                    // The yields come from the other file, so the correction does too. A scale
                    // weight typed in here is kept, to be applied again.
                    Run(conn, tx, @"
UPDATE main.jobs SET
    (cal_factor, cal_baseline) = (SELECT s.cal_factor, s.cal_baseline FROM src.jobs s WHERE s.id=@2),
    (scale_kg, scale_use) = (SELECT CASE WHEN main.jobs.scale_kg>0 THEN main.jobs.scale_kg ELSE s.scale_kg END,
                                    CASE WHEN main.jobs.scale_kg>0 THEN main.jobs.scale_use ELSE s.scale_use END
                             FROM src.jobs s WHERE s.id=@2)
WHERE id=@1", id2, j.SourceId);

                    const string cols = "timestamp, latitude, longitude, elevation, speed, heading, yield_kg_ha, moisture, "
                        + "ha_accumulated, sensor1_raw, sensor2_raw, rpm, paddle_hz, min_cycle_ms, gate_rejects";
                    Run(conn, tx, $"INSERT INTO main.yield_data (job_id, {cols}) "
                        + $"SELECT @1, {cols} FROM src.yield_data WHERE job_id=@2 ORDER BY id", id2, j.SourceId);

                    Run(conn, tx, "DELETE FROM main.import_rejected WHERE job_key=@1", j.Key);
                }

                foreach (var j in rejected)
                    Run(conn, tx, "INSERT OR IGNORE INTO main.import_rejected (job_key) VALUES (@1)", j.Key);

                tx.Commit();
            }
            Props.WriteActivityLog($"Jobs imported: {added} added, {replaced} replaced, {rejected.Count} rejected.");
            return (added, replaced);
        }

        private static object DbId(int id) => id > 0 ? (object)id : DBNull.Value;

        private static int Map(Dictionary<int, int> done, int sourceId, Func<int, int> find)
        {
            if (sourceId <= 0) return -1;
            if (!done.TryGetValue(sourceId, out int id)) done[sourceId] = id = find(sourceId);
            return id;
        }

        private static List<object[]> Rows(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] values)
        {
            var rows = new List<object[]>();
            using var cmd = Command(conn, tx, sql, values);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var row = new object[r.FieldCount];
                r.GetValues(row);
                rows.Add(row);
            }
            return rows;
        }

        private static int NewId(SQLiteConnection conn, SQLiteTransaction tx) =>
            Convert.ToInt32(Scalar(conn, tx, "SELECT last_insert_rowid()"));

        // By when it was created, not by name: two combines can both be called Default, with
        // different calibrations.
        private static int ProfileHere(SQLiteConnection conn, SQLiteTransaction tx, int id)
        {
            var s = Rows(conn, tx, "SELECT name, combine_id, created_at FROM src.profiles WHERE id=@1", id).FirstOrDefault();
            if (s == null) return -1;
            object found = Scalar(conn, tx, "SELECT id FROM main.profiles WHERE created_at=@1 ORDER BY id LIMIT 1", s[2]);
            if (found != null) return Convert.ToInt32(found);

            string baseName = CombineName(s[0].ToString(), s[1].ToString()), name = baseName;
            var used = Rows(conn, tx, "SELECT name FROM main.profiles").Select(x => x[0].ToString()).ToList();
            for (int n = 2; used.Any(u => Same(u, name)); n++) name = $"{baseName} {n}";

            Run(conn, tx, @"
INSERT INTO main.profiles (name, combine_id, created_at, temp_offset, temp_scale, moist_scale, sensor_baseline, baseline_set_at, imported)
SELECT @1, combine_id, created_at, temp_offset, temp_scale, moist_scale, sensor_baseline, baseline_set_at, 1
FROM src.profiles WHERE id=@2", name, id);
            return NewId(conn, tx);
        }

        // The bushel weight turns the stored kg into bushels, so a crop with another one is
        // another crop.
        private static int CropHere(SQLiteConnection conn, SQLiteTransaction tx, int id)
        {
            var s = Rows(conn, tx, "SELECT name, test_weight FROM src.crops WHERE id=@1", id).FirstOrDefault();
            if (s == null) return -1;
            string name = s[0].ToString();
            double weight = Convert.ToDouble(s[1]);
            string other = $"{name} ({weight.ToString("0.#", CultureInfo.InvariantCulture)} {Props.TestWeightUnit})";

            var here = Rows(conn, tx, "SELECT id, name, test_weight FROM main.crops ORDER BY id");
            foreach (var c in here)
                if ((Same(c[1].ToString(), name) || Same(c[1].ToString(), other)) && Math.Abs(Convert.ToDouble(c[2]) - weight) < 0.05)
                    return Convert.ToInt32(c[0]);

            if (here.Any(c => Same(c[1].ToString(), name))) name = other;
            Run(conn, tx, @"
INSERT INTO main.crops (name, category, test_weight, market_moisture, dry_moisture, moisture_offset, moist_scale)
SELECT @1, category, test_weight, market_moisture, dry_moisture, moisture_offset, moist_scale FROM src.crops WHERE id=@2", name, id);
            return NewId(conn, tx);
        }

        // Width and offset set where a job's ground is drawn, so they have to match too.
        private static int HeaderHere(SQLiteConnection conn, SQLiteTransaction tx, int id)
        {
            var s = Rows(conn, tx, "SELECT name, cut_width, fwd_offset FROM src.headers WHERE id=@1", id).FirstOrDefault();
            if (s == null) return -1;
            string name = s[0].ToString();
            double width = Convert.ToDouble(s[1]), offset = Convert.ToDouble(s[2]);

            var here = Rows(conn, tx, "SELECT id, name, cut_width, fwd_offset FROM main.headers ORDER BY id");
            // An added one is "name 2", "name 3"...
            bool Named(string n) => Same(n, name)
                || (n.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase) && int.TryParse(n.Substring(name.Length + 1), out _));
            foreach (var h in here)
                if (Named(h[1].ToString()) && Math.Abs(Convert.ToDouble(h[2]) - width) < 0.005
                    && Math.Abs(Convert.ToDouble(h[3]) - offset) < 0.005)
                    return Convert.ToInt32(h[0]);

            string newName = name;
            for (int n = 2; here.Any(h => Same(h[1].ToString(), newName)); n++) newName = $"{name} {n}";
            Run(conn, tx, @"
INSERT INTO main.headers (name, header_type, cut_width, fwd_offset)
SELECT @1, header_type, cut_width, fwd_offset FROM src.headers WHERE id=@2", newName, id);
            return NewId(conn, tx);
        }

        private static int FieldHere(SQLiteConnection conn, SQLiteTransaction tx, int id)
        {
            var s = Rows(conn, tx, "SELECT name FROM src.fields WHERE id=@1", id).FirstOrDefault();
            if (s == null) return -1;
            foreach (var f in Rows(conn, tx, "SELECT id, name FROM main.fields ORDER BY id"))
                if (Same(f[1].ToString(), s[0].ToString())) return Convert.ToInt32(f[0]);
            Run(conn, tx, "INSERT INTO main.fields (name, boundary) SELECT name, boundary FROM src.fields WHERE id=@1", id);
            return NewId(conn, tx);
        }

        // Only used to recalculate the imported jobs (CalibrationRepo.GetForJob). Marked, so
        // that they never become the calibration this combine records with.
        private static void CopyCalibrations(SQLiteConnection conn, SQLiteTransaction tx,
            int srcProfile, int srcCrop, int profile, int crop)
        {
            Run(conn, tx, @"
INSERT INTO main.calibrations (profile_id, crop_id, sensor_baseline, yield_factor, processing_delay_sec, calibrated_at, imported)
SELECT @1, @2, s.sensor_baseline, s.yield_factor, s.processing_delay_sec, s.calibrated_at, 1
FROM src.calibrations s
WHERE s.profile_id=@3 AND s.crop_id=@4 AND NOT EXISTS (
    SELECT 1 FROM main.calibrations c
    WHERE c.profile_id=@1 AND c.crop_id=@2 AND c.calibrated_at=s.calibrated_at
      AND c.yield_factor=s.yield_factor AND c.sensor_baseline=s.sensor_baseline)
ORDER BY s.id", profile, crop, srcProfile, srcCrop);
        }
    }
}
