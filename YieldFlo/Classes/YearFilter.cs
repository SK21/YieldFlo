using System.Collections.Generic;
using System.Windows.Forms;
using YieldFlo.Language;

namespace YieldFlo.Classes
{
    /// <summary>"All years" and the years of a list of yyyy-MM-dd dates, in a drop-down.</summary>
    public class YearFilter
    {
        private string _year = "";          // empty = all
        private string _mustShow;           // of the last Fill

        /// <summary>More than one year, so there is something to choose.</summary>
        public bool HasChoice { get; private set; }

        private static string YearOf(string date) => date != null && date.Length >= 4 ? date.Substring(0, 4) : "";

        /// <summary>
        /// Lists the years, oldest first, and keeps the choice. mustShow is the date of the job
        /// being recorded: when that is a new one and the choice hides it, all years are shown.
        /// Another year can still be chosen after that.
        /// </summary>
        public void Fill(ComboBox cbo, List<string> dates, string mustShow = null)
        {
            var years = new SortedSet<string>();
            foreach (string d in dates) if (YearOf(d) != "") years.Add(YearOf(d));
            HasChoice = years.Count > 1;
            if (mustShow != null && mustShow != _mustShow) Show(mustShow);
            _mustShow = mustShow;
            if (!years.Contains(_year)) _year = "";

            cbo.Items.Clear();
            cbo.Items.Add(Lang.lgAllYears);
            foreach (string y in years) cbo.Items.Add(y);
            cbo.SelectedIndex = _year == "" ? 0 : cbo.Items.IndexOf(_year);
        }

        /// <summary>Back to all years, when the choice hides this date.</summary>
        public void Show(string date) { if (!Shows(date)) _year = ""; }

        public void Take(ComboBox cbo) =>
            _year = cbo.SelectedIndex > 0 ? (string)cbo.SelectedItem : "";

        public bool Shows(string date) => _year == "" || YearOf(date) == _year;
    }
}
