using System.Collections.Generic;
using System.Windows.Forms;
using YieldFlo.Language;

namespace YieldFlo.Classes
{
    /// <summary>"All years" and the years of a list of yyyy-MM-dd dates, in a drop-down.</summary>
    public class YearFilter
    {
        private string _year = "";          // empty = all

        /// <summary>More than one year, so there is something to choose.</summary>
        public bool HasChoice { get; private set; }

        private static string YearOf(string date) => date != null && date.Length >= 4 ? date.Substring(0, 4) : "";

        /// <summary>
        /// Lists the years, oldest first, and keeps the choice. mustShow is a date that has to
        /// stay in the list; a choice that hides it goes back to all years.
        /// </summary>
        public void Fill(ComboBox cbo, List<string> dates, string mustShow = null)
        {
            var years = new SortedSet<string>();
            foreach (string d in dates) if (YearOf(d) != "") years.Add(YearOf(d));
            HasChoice = years.Count > 1;
            if (!years.Contains(_year) || (mustShow != null && YearOf(mustShow) != _year)) _year = "";

            cbo.Items.Clear();
            cbo.Items.Add(Lang.lgAllYears);
            foreach (string y in years) cbo.Items.Add(y);
            cbo.SelectedIndex = _year == "" ? 0 : cbo.Items.IndexOf(_year);
        }

        public void Take(ComboBox cbo) =>
            _year = cbo.SelectedIndex > 0 ? (string)cbo.SelectedItem : "";

        public bool Shows(string date) => _year == "" || YearOf(date) == _year;
    }
}
