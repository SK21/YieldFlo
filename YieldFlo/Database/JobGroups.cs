using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;

namespace YieldFlo.Database
{
    public class GroupJob
    {
        public int Id, CropId, HeaderId, FieldId, GroupId;
        public string Name, Date, Combine;      // Combine: the profile name, also of a job recorded here
        public double Ha, Kg;
    }

    /// <summary>Jobs shown together as one: the same field and crop, cut by several combines.</summary>
    public class JobGroup
    {
        public int Id;                          // 0 = only suggested
        public string Name;
        public List<GroupJob> Jobs = new List<GroupJob>();      // oldest first

        public string Date => Jobs[0].Date;
        public int CropId => Jobs[0].CropId;
        public double Kg => Jobs.Sum(j => j.Kg);
        /// <summary>The jobs' areas added up; ground cut by more than one counts each time.</summary>
        public double CountedHa => Jobs.Sum(j => j.Ha);

        /// <summary>In a list of jobs, a group has a number no job can have.</summary>
        public int ListId => -1000 - Id;
        public static bool IsGroup(int listId) => listId <= -1000;
    }

    /// <summary>
    /// A group is only a record of which jobs belong together. The jobs are never changed by it.
    /// </summary>
    public static class JobGroups
    {
        /// <summary>Every job that has points and a crop, oldest first.</summary>
        public static List<GroupJob> AllJobs(DB db)
        {
            var groups = new Dictionary<int, int>();
            using (var conn = db.OpenConnection())
            using (var cmd = new SQLiteCommand(
                "SELECT id, group_id FROM jobs WHERE EXISTS (SELECT 1 FROM yield_data y WHERE y.job_id=jobs.id)", conn))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) groups[r.GetInt32(0)] = r.GetInt32(1);

            var profiles = db.Profiles.GetAll().ToDictionary(p => p.id, p => p.name);
            return db.Jobs.GetAll().Where(j => j.cropId > 0 && groups.ContainsKey(j.id))
                .Select(j => new GroupJob
                {
                    Id = j.id, CropId = j.cropId, HeaderId = j.headerId, FieldId = j.fieldId, GroupId = groups[j.id],
                    Name = j.name, Date = j.date, Ha = j.ha, Kg = j.kg,
                    Combine = profiles.TryGetValue(j.profileId, out string p) ? p : "",
                })
                .OrderBy(j => j.Date, StringComparer.Ordinal).ThenBy(j => j.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(j => j.Id).ToList();
        }

        /// <summary>The groups, oldest first. One left with a single job is no group any more.</summary>
        public static List<JobGroup> GetAll(DB db)
        {
            var names = new Dictionary<int, string>();
            using (var conn = db.OpenConnection())
            {
                using (var cmd = new SQLiteCommand(@"
DELETE FROM job_groups WHERE (SELECT COUNT(*) FROM jobs WHERE group_id=job_groups.id) < 2;
UPDATE jobs SET group_id=0 WHERE group_id<>0 AND group_id NOT IN (SELECT id FROM job_groups);", conn))
                    cmd.ExecuteNonQuery();
                using (var cmd = new SQLiteCommand("SELECT id, name FROM job_groups", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) names[r.GetInt32(0)] = r.GetString(1);
            }
            if (names.Count == 0) return new List<JobGroup>();

            return AllJobs(db).Where(j => names.ContainsKey(j.GroupId)).GroupBy(j => j.GroupId)
                .Select(g => new JobGroup { Id = g.Key, Name = names[g.Key], Jobs = g.ToList() })
                .OrderBy(g => g.Date, StringComparer.Ordinal).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Makes a group of exactly these jobs, or changes group id to them. Returns its id.</summary>
        public static int Save(DB db, int id, string name, IEnumerable<int> jobIds)
        {
            using var conn = db.OpenConnection();
            using var tx = conn.BeginTransaction();
            if (id > 0)
            {
                Run(conn, tx, "UPDATE job_groups SET name=@1 WHERE id=@2", name, id);
                Run(conn, tx, "UPDATE jobs SET group_id=0 WHERE group_id=@1", id);
            }
            else
            {
                Run(conn, tx, "INSERT INTO job_groups (name) VALUES (@1)", name);
                using var cmd = new SQLiteCommand("SELECT last_insert_rowid()", conn, tx);
                id = Convert.ToInt32(cmd.ExecuteScalar());
            }
            foreach (int j in jobIds) Run(conn, tx, "UPDATE jobs SET group_id=@1 WHERE id=@2", id, j);
            tx.Commit();
            return id;
        }

        public static void Ungroup(DB db, int id)
        {
            using var conn = db.OpenConnection();
            using var tx = conn.BeginTransaction();
            Run(conn, tx, "UPDATE jobs SET group_id=0 WHERE group_id=@1", id);
            Run(conn, tx, "DELETE FROM job_groups WHERE id=@1", id);
            tx.Commit();
        }

        private static void Run(SQLiteConnection conn, SQLiteTransaction tx, string sql, params object[] values)
        {
            using var cmd = new SQLiteCommand(sql, conn, tx);
            for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("@" + (i + 1), values[i]);
            cmd.ExecuteNonQuery();
        }
    }
}
