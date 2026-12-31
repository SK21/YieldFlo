using System;
using System.Globalization;
using System.IO;
using System.Text;
using YieldFlo.Database;

namespace YieldFlo.Classes
{
    public static class CsvExporter
    {
        /// <summary>
        /// Exports all YieldDataPoints for a job to a CSV file.
        /// Returns the output file path, or null on error.
        /// </summary>
        public static string ExportJob(int jobId, string jobName, string path)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(Header);
                if (!AddJob(sb, jobId, null)) return null;
                File.WriteAllText(path, sb.ToString());
                return path;
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("CsvExporter: " + ex.Message);
                return null;
            }
        }

        /// <summary>The jobs of a group in one file, one after the other, with the combine as last column.</summary>
        public static string ExportGroup(JobGroup group, string path)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(Header + ",Combine");
                bool any = false;
                foreach (var j in group.Jobs) any |= AddJob(sb, j.Id, Plain(j.Combine));
                if (!any) return null;
                File.WriteAllText(path, sb.ToString());
                return path;
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("CsvExporter: " + ex.Message);
                return null;
            }
        }

        // Columns 0-5 match RC's YieldOverlayCreator expected format (parsed by position).
        // Extra columns follow. RC finds BushelWeight_kg and Crop by name, to show the
        // yield in bushels. New columns go at the end.
        private const string Header = "Timestamp,Latitude,Longitude,WidthMeters,Yield_kgha,ElevationMeters,Speed_kmh,Heading,Moisture_pct,HaAccumulated,Sensor1Raw,BushelWeight_kg,Crop";

        // A comma or a quote would split the columns.
        private static string Plain(string text) => string.Join(" ", (text ?? "").Split(new[] { ',', '"', '\r', '\n', ' ' },
            StringSplitOptions.RemoveEmptyEntries));

        private static bool AddJob(StringBuilder sb, int jobId, string combine)
        {
                var points = Core.Database.YieldData.GetByJob(jobId);
                if (points == null || points.Count == 0) return false;

                // Same treatment the map gives them, so the exported file and the
                // picture on screen agree. Without this the CSV would still carry the
                // raw pass ends and every downstream map built from it would show the
                // blue headland the operator was just told had been dealt with.
                PassTransients.Apply(points);

                // Crop and header width from the job record.
                double headerWidthM = 9.144;
                // Empty when the job has no crop.
                string bushelWeight = "", crop = "";
                foreach (var j in Core.Database.Jobs.GetAll())
                {
                    if (j.id != jobId) continue;
                    if (j.cropId > 0)
                    {
                        foreach (var c in Core.Database.Crops.GetAll())
                        {
                            if (c.id != j.cropId) continue;
                            bushelWeight = (c.testWeight * Props.KgPerLb).ToString("F4", CultureInfo.InvariantCulture);
                            crop = Plain(c.name);
                            break;
                        }
                    }
                    if (j.headerId > 0)
                    {
                        foreach (var h in Core.Database.Headers.GetAll())
                        {
                            if (h.id == j.headerId) { headerWidthM = h.widthM; break; }
                        }
                    }
                    break;
                }

                foreach (var p in points)
                {
                    // Always a decimal point, whatever the app's language: a decimal comma
                    // splits the columns, and RC then reads the wrong positions.
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0:yyyy-MM-dd HH:mm:ss},{1:F7},{2:F7},{3:F3},{4:F1},{5:F2},{6:F2},{7:F1},{8:F1},{9:F4},{10:F4},{11},{12}",
                        p.Timestamp, p.Latitude, p.Longitude, headerWidthM, p.YieldRate, p.Elevation,
                        p.Speed, p.Heading, p.Moisture, p.HaAccumulated, p.Sensor1Raw, bushelWeight, crop)
                        + (combine == null ? "" : "," + combine));
                }
                return true;
        }
    }
}
