using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;

namespace YieldFlo.Database
{
    /// <summary>Points of a job cut without a long stop, on connected ground.</summary>
    public class JobPart
    {
        public DateTime From, To;           // local
        public double Ha, Kg;
        /// <summary>Not connected to the ground of the first part.</summary>
        public bool Separate;
        internal int First, Last;           // indexes into the points
        internal int Area;
    }

    /// <summary>
    /// Moves parts of a finished job to a new job, and back. The points stay as they are,
    /// apart from their running area, which starts again in each job.
    /// </summary>
    public static class JobSplitter
    {
        private const double CellM = 40, StopMinutes = 30, SmallestHa = 0.2;

        /// <summary>The job's parts, oldest first. points are from YieldDataRepo.GetByJob.</summary>
        public static List<JobPart> Parts(List<YieldDataPoint> points, double totalHa, double totalKg)
        {
            var parts = new List<JobPart>();
            if (points.Count == 0) return parts;

            var ha = Increments(points.Select(p => p.HaAccumulated).ToList());
            var area = Areas(points, ha);

            // A new part after a long stop, or where cutting goes on in another area. The points
            // between the last cut there and the first here go by the longest gap among them.
            var starts = new SortedSet<int> { 0 };
            int cur = -1, last = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0 && (points[i].Timestamp - points[i - 1].Timestamp).TotalMinutes >= StopMinutes) starts.Add(i);
                if (ha[i] <= 0) continue;
                if (cur >= 0 && area[i] != cur && starts.GetViewBetween(last + 1, i).Count == 0)
                {
                    int at = i;
                    for (int k = last + 1; k < i; k++)
                        if (points[k].Timestamp - points[k - 1].Timestamp > points[at].Timestamp - points[at - 1].Timestamp) at = k;
                    starts.Add(at);
                }
                cur = area[i];
                last = i;
            }

            var s = starts.ToList();
            for (int n = 0; n < s.Count; n++)
            {
                var p = new JobPart { First = s[n], Last = (n + 1 < s.Count ? s[n + 1] : points.Count) - 1 };
                Measure(p, points, ha, area);
                parts.Add(p);
            }

            // Bits too small to be a field go with the part nearest in time.
            while (parts.Count > 1)
            {
                int i = parts.FindIndex(p => p.Ha < SmallestHa);
                if (i < 0) break;
                int into = i == 0 ? 1 : i == parts.Count - 1 ? i - 1
                    : parts[i].From - parts[i - 1].To <= parts[i + 1].From - parts[i].To ? i - 1 : i + 1;
                int lo = Math.Min(i, into);
                var p2 = new JobPart { First = parts[lo].First, Last = parts[lo + 1].Last };
                Measure(p2, points, ha, area);
                parts.RemoveRange(lo, 2);
                parts.Insert(lo, p2);
            }

            // As the job's own totals, which are counted more often than the points are stored.
            double sumHa = parts.Sum(p => p.Ha), sumKg = parts.Sum(p => p.Kg);
            foreach (var p in parts)
            {
                p.Separate = p.Area != parts[0].Area;
                double share = sumHa > 0 ? p.Ha / sumHa : 0;
                p.Kg = totalKg * (sumKg > 0 ? p.Kg / sumKg : share);
                p.Ha = totalHa * share;
            }
            return parts;
        }

        private static void Measure(JobPart p, List<YieldDataPoint> points, double[] ha, int[] area)
        {
            p.From = points[p.First].Timestamp;
            p.To   = points[p.Last].Timestamp;
            var most = new Dictionary<int, double>();
            for (int i = p.First; i <= p.Last; i++)
            {
                p.Ha += ha[i];
                p.Kg += ha[i] * points[i].YieldRate;
                if (ha[i] > 0) { most.TryGetValue(area[i], out double sum); most[area[i]] = sum + ha[i]; }
            }
            p.Area = most.Count > 0 ? most.OrderByDescending(m => m.Value).First().Key : -1;
        }

        // The running area starts again when a job is resumed.
        private static double[] Increments(IList<double> running)
        {
            var inc = new double[running.Count];
            double prev = 0;
            for (int i = 0; i < inc.Length; i++)
            {
                inc[i] = Math.Max(0, running[i] - prev);
                prev = running[i];
            }
            return inc;
        }

        // Numbers the pieces of ground that don't touch: cut squares are joined to their neighbours.
        private static int[] Areas(List<YieldDataPoint> points, double[] ha)
        {
            double my = 110574, mx = 111320 * Math.Cos(points[0].Latitude * Math.PI / 180);
            (int, int) Cell(YieldDataPoint p) => ((int)Math.Floor((p.Longitude - points[0].Longitude) * mx / CellM),
                                                  (int)Math.Floor((p.Latitude  - points[0].Latitude)  * my / CellM));
            var cells = new Dictionary<(int, int), int>();
            for (int i = 0; i < points.Count; i++) if (ha[i] > 0) cells[Cell(points[i])] = -1;

            int n = 0;
            var todo = new Stack<(int x, int y)>();
            foreach (var start in cells.Keys.ToList())
            {
                if (cells[start] >= 0) continue;
                cells[start] = n;
                todo.Push(start);
                while (todo.Count > 0)
                {
                    var c = todo.Pop();
                    for (int x = c.x - 1; x <= c.x + 1; x++)
                        for (int y = c.y - 1; y <= c.y + 1; y++)
                            if (cells.TryGetValue((x, y), out int v) && v < 0) { cells[(x, y)] = n; todo.Push((x, y)); }
                }
                n++;
            }
            return points.Select((p, i) => ha[i] > 0 ? cells[Cell(p)] : -1).ToArray();
        }

        /// <summary>
        /// Moves parts to a new job and returns its id. The first part has to stay: an import
        /// recognises a job by its first point.
        /// </summary>
        public static int Split(DB db, int jobId, List<YieldDataPoint> points, List<JobPart> move,
                                string name, int fieldId, int cropId)
        {
            if (move.Count == 0 || move.Any(p => p.First == 0)) throw new ArgumentException("parts");
            double ha = move.Sum(p => p.Ha), kg = move.Sum(p => p.Kg);

            using var conn = db.OpenConnection();
            using var tx = conn.BeginTransaction();

            // import_sig: a part of an imported job is not recorded here either.
            Run(conn, tx, @"
INSERT INTO jobs (name, field_id, crop_id, profile_id, header_id, status, total_ha, total_kg, import_sig, split_from, cal_factor, cal_baseline)
SELECT @2, @3, @4, profile_id, header_id, 'Complete', @5, @6, CASE WHEN import_sig='' THEN '' ELSE 'split' END, id,
       CASE WHEN crop_id=@4 THEN cal_factor ELSE 0 END, CASE WHEN crop_id=@4 THEN cal_baseline ELSE 0 END
FROM jobs WHERE id=@1", jobId, name, fieldId > 0 ? (object)fieldId : DBNull.Value, cropId, ha, kg);
            int newId;
            using (var cmd = new SQLiteCommand("SELECT last_insert_rowid()", conn, tx)) newId = Convert.ToInt32(cmd.ExecuteScalar());

            using (var cmd = new SQLiteCommand("UPDATE yield_data SET job_id=@n WHERE id=@id", conn, tx))
            {
                cmd.Parameters.AddWithValue("@n", newId);
                var id = cmd.Parameters.Add("@id", System.Data.DbType.Int32);
                foreach (var p in move)
                    for (int i = p.First; i <= p.Last; i++) { id.Value = points[i].Id; cmd.ExecuteNonQuery(); }
            }
            Run(conn, tx, "UPDATE jobs SET total_ha=total_ha-@2, total_kg=total_kg-@3 WHERE id=@1", jobId, ha, kg);

            // The running area before the split is needed for both.
            var inc = Increments(points.Select(p => p.HaAccumulated).ToList());
            var moved = new HashSet<int>(move.SelectMany(p => Enumerable.Range(p.First, p.Last - p.First + 1)));
            WriteRunning(conn, tx, Enumerable.Range(0, points.Count).Where(i => !moved.Contains(i)).Select(i => (points[i].Id, points[i].HaAccumulated, inc[i])));
            WriteRunning(conn, tx, Enumerable.Range(0, points.Count).Where(moved.Contains).Select(i => (points[i].Id, points[i].HaAccumulated, inc[i])));

            Finish(conn, tx, jobId);
            Finish(conn, tx, newId);
            Run(conn, tx, "UPDATE jobs SET started_at=(SELECT datetime(MIN(timestamp)) FROM yield_data WHERE job_id=@1) WHERE id=@1", newId);
            tx.Commit();
            return newId;
        }

        /// <summary>Puts a split-off job back into the job it came from.</summary>
        public static void Join(DB db, int jobId)
        {
            int parent = ParentOf(db, jobId);
            if (parent <= 0) throw new ArgumentException("not split off");

            var all = new List<(int id, DateTime at, double running, double inc)>();
            foreach (int id in new[] { parent, jobId })
            {
                var points = db.YieldData.GetByJob(id);
                var inc = Increments(points.Select(p => p.HaAccumulated).ToList());
                for (int i = 0; i < points.Count; i++) all.Add((points[i].Id, points[i].Timestamp, points[i].HaAccumulated, inc[i]));
            }

            using var conn = db.OpenConnection();
            using var tx = conn.BeginTransaction();
            Run(conn, tx, "UPDATE yield_data SET job_id=@1 WHERE job_id=@2", parent, jobId);
            WriteRunning(conn, tx, all.OrderBy(p => p.at).ThenBy(p => p.id).Select(p => (p.id, p.running, p.inc)));
            Run(conn, tx, @"
UPDATE jobs SET total_ha=total_ha+(SELECT total_ha FROM jobs WHERE id=@2),
                total_kg=total_kg+(SELECT total_kg FROM jobs WHERE id=@2) WHERE id=@1", parent, jobId);
            Run(conn, tx, "UPDATE jobs SET split_from=@1 WHERE split_from=@2", parent, jobId);
            Run(conn, tx, "DELETE FROM jobs WHERE id=@1", jobId);
            Finish(conn, tx, parent);
            tx.Commit();
        }

        /// <summary>The job this one was split from, while that still exists, else -1.</summary>
        public static int ParentOf(DB db, int jobId)
        {
            using var conn = db.OpenConnection();
            using var cmd = new SQLiteCommand(
                "SELECT p.id FROM jobs j JOIN jobs p ON p.id=j.split_from WHERE j.id=@1", conn);
            cmd.Parameters.AddWithValue("@1", jobId);
            object id = cmd.ExecuteScalar();
            return id == null ? -1 : Convert.ToInt32(id);
        }

        /// <summary>Whether any of these jobs has parts split off.</summary>
        public static bool AnySplit(DB db, IEnumerable<int> jobIds)
        {
            string ids = string.Join(",", jobIds);
            if (ids == "") return false;
            using var conn = db.OpenConnection();
            using var cmd = new SQLiteCommand($"SELECT EXISTS(SELECT 1 FROM jobs WHERE split_from IN ({ids}))", conn);
            return Convert.ToInt32(cmd.ExecuteScalar()) != 0;
        }

        // A scale weight was for the job as it was before.
        private static void Finish(SQLiteConnection conn, SQLiteTransaction tx, int jobId) =>
            Run(conn, tx, @"
UPDATE jobs SET scale_kg=0, scale_use=1,
    ended_at=(SELECT datetime(MAX(timestamp)) FROM yield_data WHERE job_id=@1) WHERE id=@1", jobId);

        private static void WriteRunning(SQLiteConnection conn, SQLiteTransaction tx, IEnumerable<(int id, double was, double inc)> points)
        {
            using var cmd = new SQLiteCommand("UPDATE yield_data SET ha_accumulated=@a WHERE id=@id", conn, tx);
            var a  = cmd.Parameters.Add("@a", System.Data.DbType.Double);
            var id = cmd.Parameters.Add("@id", System.Data.DbType.Int32);
            double sum = 0;
            foreach (var p in points)
            {
                sum += p.inc;
                if (Math.Abs(sum - p.was) < 1e-9) continue;
                a.Value = sum;
                id.Value = p.id;
                cmd.ExecuteNonQuery();
            }
        }

        private static void Run(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] values)
        {
            using var cmd = new SQLiteCommand(sql, conn, tx);
            for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("@" + (i + 1), values[i]);
            cmd.ExecuteNonQuery();
        }
    }
}
