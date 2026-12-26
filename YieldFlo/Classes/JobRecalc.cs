using System.Linq;
using System.Windows.Forms;
using YieldFlo.Forms;
using YieldFlo.Language;

namespace YieldFlo.Classes
{
    /// <summary>Recalculates one job with the calibration of its harvest.</summary>
    public static class JobRecalc
    {
        /// <summary>
        /// With no calibration for the crop it asks for a Yield Factor, which is then kept with
        /// the job. Returns false when nothing was changed.
        /// </summary>
        public static bool Run(IWin32Window owner, int jobId)
        {
            var job = Core.Database.Jobs.GetAll().FirstOrDefault(j => j.id == jobId);
            if (job.id != jobId || job.profileId <= 0 || job.cropId <= 0) return false;

            double widthM = 9.144;
            foreach (var h in Core.Database.Headers.GetAll())
                if (h.id == job.headerId) { widthM = h.widthM; break; }

            var cal = Core.Database.Calibrations.GetForJob(jobId, job.profileId, job.cropId);
            bool? ownCal = null;
            if (!Core.Database.Calibrations.HasForJob(jobId, job.profileId, job.cropId))
            {
                string crop = Core.Database.Crops.GetAll().First(c => c.id == job.cropId).name;
                if (jobId == Core.Collector?.ActiveJobId)
                {
                    frmMsgBox.Inform(owner, string.Format(Lang.lgNoCalActive, crop), Lang.lgRecalcMap);
                    return false;
                }
                if (!frmMsgBox.Ask(owner, string.Format(Lang.lgNoCalPrompt, crop), Lang.lgRecalcMap)) return false;
                using (var pad = new frmNumpad(0.01, 999, 0, 2, Lang.lgYieldFactor))
                {
                    if (pad.ShowDialog(owner) != DialogResult.OK || pad.ReturnValue < 0.01) return false;
                    cal.yieldFactor = pad.ReturnValue;
                }
                ownCal = true;
            }

            var (rows, newTotal) = Core.Database.YieldData.RecalculateJob(
                jobId, cal.baseline, cal.yieldFactor, widthM, ownCal);

            // If this is the job currently recording, the collector's running total
            // must adopt the new figure or its next lifecycle write undoes the rescale.
            if (rows > 0) Core.Collector?.SyncTotalKg(jobId, newTotal);
            return rows > 0;
        }
    }
}
