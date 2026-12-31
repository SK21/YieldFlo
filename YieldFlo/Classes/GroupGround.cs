using System;
using System.Collections.Generic;
using System.Linq;
using YieldFlo.Database;
using YieldFlo.Forms;

namespace YieldFlo.Classes
{
    /// <summary>Where jobs were cut: which belong together, and how much ground they share.</summary>
    public static class GroupGround
    {
        private const double MPerLat = 111320.0;

        // ── Suggestions ──────────────────────────────────────────────────────
        // How much of the smaller job is within a square of the other one. On the 2026 test data,
        // jobs on the same field scored 0.66 to 1.00 and others 0.31 or less.
        private const double SquareM = 30, SameField = 0.5;
        private const int MaxDaysApart = 14;

        // The squares each job was cut in, kept because the window looks again after every change.
        private static readonly Dictionary<string, HashSet<(int, int)>> _squares = new Dictionary<string, HashSet<(int, int)>>();
        private static double _mPerLon = double.NaN;

        private static HashSet<(int, int)> Squares(DB db, GroupJob j)
        {
            string key = j.Id + ":" + j.Ha.ToString("R");
            if (_squares.TryGetValue(key, out var set)) return set;
            set = new HashSet<(int, int)>();
            double prev = 0;
            foreach (var p in db.YieldData.GetByJob(j.Id))
            {
                double inc = p.HaAccumulated - prev;
                prev = p.HaAccumulated;
                if (inc <= 0) continue;
                if (double.IsNaN(_mPerLon)) _mPerLon = MPerLat * Math.Cos(p.Latitude * Math.PI / 180);
                set.Add(((int)Math.Floor(p.Longitude * _mPerLon / SquareM), (int)Math.Floor(p.Latitude * MPerLat / SquareM)));
            }
            return _squares[key] = set;
        }

        private static double Shared(HashSet<(int x, int y)> a, HashSet<(int x, int y)> b)
        {
            if (a.Count > b.Count) (a, b) = (b, a);
            if (a.Count == 0) return 0;
            int near = 0;
            foreach (var c in a)
            {
                bool found = false;
                for (int i = -1; i < 2 && !found; i++)
                    for (int k = -1; k < 2 && !found; k++) found = b.Contains((c.x + i, c.y + k));
                if (found) near++;
            }
            return near / (double)a.Count;
        }

        /// <summary>
        /// Groups to suggest among jobs of one crop. With a group that exists already, the
        /// suggestion is to add to it, and has its id.
        /// </summary>
        public static List<JobGroup> Suggest(DB db, List<GroupJob> jobs, List<JobGroup> groups)
        {
            var result = new List<JobGroup>();
            if (jobs.Count < 2) return result;

            var cells = jobs.Select(j => Squares(db, j)).ToList();
            var part = Enumerable.Range(0, jobs.Count).ToArray();
            for (int i = 0; i < jobs.Count; i++)
                for (int k = i + 1; k < jobs.Count; k++)
                {
                    if (DaysApart(jobs[i].Date, jobs[k].Date) > MaxDaysApart || Shared(cells[i], cells[k]) < SameField) continue;
                    int from = part[k], to = part[i];
                    for (int n = 0; n < part.Length; n++) if (part[n] == from) part[n] = to;
                }

            foreach (var set in Enumerable.Range(0, jobs.Count).GroupBy(i => part[i]))
            {
                var members = set.Select(i => jobs[i]).ToList();
                var ids = members.Select(j => j.GroupId).Where(g => g > 0).Distinct().ToList();
                if (members.Count < 2 || ids.Count > 1 || members.All(j => j.GroupId > 0)) continue;
                var old = groups.FirstOrDefault(g => ids.Contains(g.Id));
                if (old != null) members = members.Union(jobs.Where(j => j.GroupId == old.Id)).ToList();
                result.Add(new JobGroup { Id = old?.Id ?? 0, Name = old?.Name, Jobs = members });
            }
            return result;
        }

        private static double DaysApart(string a, string b) =>
            DateTime.TryParse(a, out var x) && DateTime.TryParse(b, out var y) ? Math.Abs((x - y).TotalDays) : double.MaxValue;

        // ── Ground in another field ──────────────────────────────────────────
        // Pieces of ground this far apart are different fields, as in the warning while
        // recording. Less than SmallestHa can't be split off, so it isn't mentioned.
        private const double OtherFieldM = 800, FarSquareM = 50, SmallestHa = 0.2;

        /// <summary>What a job cut away from the field most of the jobs' ground is in.</summary>
        public class FarGround
        {
            public GroupJob Job;
            public double Ha, Metres;           // Metres: to the nearest ground of that field
            public DateTime From;               // local
        }

        /// <summary>Ground the jobs cut in another field than the largest one, oldest first.</summary>
        public static List<FarGround> Far(DB db, List<GroupJob> jobs)
        {
            var cells = new Dictionary<(int x, int y), int>();
            var cuts = new List<(GroupJob job, (int x, int y) cell, double ha, DateTime at)>();
            double mPerLon = double.NaN;
            foreach (var j in jobs)
            {
                double prev = 0, sum = 0;
                int first = cuts.Count;
                foreach (var p in db.YieldData.GetByJob(j.Id))
                {
                    double inc = p.HaAccumulated - prev;
                    prev = p.HaAccumulated;
                    if (inc <= 0) continue;
                    if (double.IsNaN(mPerLon)) mPerLon = MPerLat * Math.Cos(p.Latitude * Math.PI / 180);
                    var cell = ((int)Math.Floor(p.Longitude * mPerLon / FarSquareM), (int)Math.Floor(p.Latitude * MPerLat / FarSquareM));
                    cells[cell] = -1;
                    cuts.Add((j, cell, inc, p.Timestamp));
                    sum += inc;
                }
                // As the job's own total, which is counted more often than the points are stored.
                for (int i = first; i < cuts.Count; i++)
                    cuts[i] = (j, cuts[i].cell, cuts[i].ha * j.Ha / sum, cuts[i].at);
            }

            // Numbers the fields: squares within the distance of each other are one.
            int reach = (int)(OtherFieldM / FarSquareM), fields = 0;
            var todo = new Stack<(int x, int y)>();
            foreach (var start in cells.Keys.ToList())
            {
                if (cells[start] >= 0) continue;
                cells[start] = fields;
                todo.Push(start);
                while (todo.Count > 0)
                {
                    var c = todo.Pop();
                    for (int x = -reach; x <= reach; x++)
                        for (int y = -reach; y <= reach; y++)
                        {
                            if (x * x + y * y > reach * reach) continue;
                            var near = (c.x + x, c.y + y);
                            if (cells.TryGetValue(near, out int f) && f < 0) { cells[near] = fields; todo.Push(near); }
                        }
                }
                fields++;
            }
            if (fields < 2) return new List<FarGround>();

            int main = cuts.GroupBy(c => cells[c.cell]).OrderByDescending(g => g.Sum(c => c.ha)).First().Key;
            var mainCells = cells.Where(c => c.Value == main).Select(c => c.Key).ToList();
            return cuts.Where(c => cells[c.cell] != main).GroupBy(c => (c.job, field: cells[c.cell]))
                .Select(g => new FarGround
                {
                    Job = g.Key.job, Ha = g.Sum(c => c.ha), From = g.Min(c => c.at),
                    Metres = g.Select(c => c.cell).Distinct().Min(a => mainCells.Min(b =>
                        Math.Sqrt(Math.Pow(a.x - b.x, 2) + Math.Pow(a.y - b.y, 2)))) * FarSquareM,
                })
                .Where(f => f.Ha >= SmallestHa).OrderBy(f => f.From).ToList();
        }

        // ── Area ─────────────────────────────────────────────────────────────

        private static readonly Dictionary<string, double> _shared = new Dictionary<string, double>();

        /// <summary>The group's area with ground cut by several of its jobs counted once.</summary>
        public static double Ha(DB db, JobGroup g) => g.CountedHa - SharedHa(db, g);

        /// <summary>
        /// The area counted more than once because several jobs cut it. Each job already counts
        /// its own overlap once.
        /// </summary>
        public static double SharedHa(DB db, JobGroup g)
        {
            // Takes about a second, and only changes with the jobs' areas.
            string key = string.Join("|", g.Jobs.Select(j => j.Id + ":" + j.Ha.ToString("R") + ":" + j.HeaderId));
            if (_shared.TryGetValue(key, out double ha)) return ha;

            var widths = db.Headers.GetAll().ToDictionary(h => h.id, h => h.widthM);
            var all = new HashSet<long>();
            long sum = 0;
            (double lat, double lon) zero = (double.NaN, 0);
            foreach (var j in g.Jobs)
            {
                var own = new HashSet<long>();
                Mark(own, db.YieldData.GetByJob(j.Id), widths.TryGetValue(j.HeaderId, out double w) ? w : 9.144, ref zero);
                sum += own.Count;
                all.UnionWith(own);
            }
            ha = Math.Min((sum - all.Count) / 10000.0, g.CountedHa - g.Jobs.Max(j => j.Ha));
            return _shared[key] = ha;
        }

        // Marks the 1 m squares whose middle was under the header. By the middle, so two passes
        // side by side don't share the squares along their edge.
        internal static void Mark(HashSet<long> cells, List<YieldDataPoint> points, double widthM, ref (double lat, double lon) zero)
        {
            for (int i = 1; i < points.Count; i++)
            {
                YieldDataPoint a = points[i - 1], b = points[i];
                double dt = (b.Timestamp - a.Timestamp).TotalSeconds;
                if (b.HaAccumulated <= a.HaAccumulated || dt <= 0 || dt > frmYieldMap.MaxBridgeSeconds) continue;
                var c = frmYieldMap.ComputeSegmentCorners(a.Latitude, a.Longitude, b.Latitude, b.Longitude,
                    a.Heading, b.Heading, widthM, frmYieldMap.MaxBridgeMeters);
                if (c == null) continue;

                if (double.IsNaN(zero.lat)) zero = (a.Latitude, a.Longitude);
                double mx = MPerLat * Math.Cos(zero.lat * Math.PI / 180);
                var x = new double[4];
                var y = new double[4];
                for (int k = 0; k < 4; k++) 
                {
                    // Off the middles of the squares, where rounding would decide what counts.
                    x[k] = (c[k].Lng - zero.lon) * mx + 0.37;
                    y[k] = (c[k].Lat - zero.lat) * MPerLat + 0.37;
                }

                for (int row = (int)Math.Ceiling(y.Min() - 0.5); row + 0.5 < y.Max(); row++)
                {
                    // Where this row of squares enters and leaves the four-sided strip.
                    double lo = double.MaxValue, hi = double.MinValue, at = row + 0.5;
                    for (int k = 0; k < 4; k++)
                    {
                        int n = (k + 1) % 4;
                        if ((y[k] <= at) == (y[n] <= at)) continue;
                        double cross = x[k] + (at - y[k]) / (y[n] - y[k]) * (x[n] - x[k]);
                        lo = Math.Min(lo, cross);
                        hi = Math.Max(hi, cross);
                    }
                    for (int col = (int)Math.Ceiling(lo - 0.5); col + 0.5 < hi; col++)
                        cells.Add(((long)row << 32) ^ (uint)col);
                }
            }
        }
    }
}
