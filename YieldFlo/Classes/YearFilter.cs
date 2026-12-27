using System;
using System.Collections.Generic;
using System.Windows.Forms;
using YieldFlo.Language;

namespace YieldFlo.Classes
{
    /// <summary>
    /// "All years" and the years of a list of yyyy-MM-dd dates, in a drop-down. The pages that
    /// list this database's jobs share one choice, kept until it is changed.
    /// </summary>
    public class YearFilter
    {
        private readonly bool _shared;
        private string _own = "";           // the choice, when not shared
        private string _year = "";          // the choice, if the list has that year; empty = all

        private static bool   _filled;
        private static string _mustShow;    // of the last Fill, on any page

        /// <summary>The year chosen for the job lists, empty for all.</summary>
        public static string Chosen => Properties.Settings.Default.JobYear;

        /// <summary>The user chose another year, on any page.</summary>
        public static event Action Changed;

        public static void Choose(string year)
        {
            if (year == Chosen) return;
            Keep(year);
            Changed?.Invoke();
        }

        private static void Keep(string year)
        {
            Properties.Settings.Default.JobYear = year;
            Properties.Settings.Default.Save();
        }

        public YearFilter(bool shared) { _shared = shared; }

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
            if (_shared)
            {
                // Not the first time: a job resumed at startup is not a new one.
                if (_filled && mustShow != null && mustShow != _mustShow) Show(mustShow);
                _filled   = true;
                _mustShow = mustShow;
            }
            _year = _shared ? Chosen : _own;
            if (!years.Contains(_year)) _year = "";

            cbo.Items.Clear();
            cbo.Items.Add(Lang.lgAllYears);
            foreach (string y in years) cbo.Items.Add(y);
            cbo.SelectedIndex = _year == "" ? 0 : cbo.Items.IndexOf(_year);
        }

        /// <summary>Back to all years, when the choice hides this date.</summary>
        public void Show(string date) { if (Chosen != "" && YearOf(date) != Chosen) Keep(""); }

        public void Take(ComboBox cbo)
        {
            _year = cbo.SelectedIndex > 0 ? (string)cbo.SelectedItem : "";
            if (_shared) Choose(_year); else _own = _year;
        }

        public bool Shows(string date) => _year == "" || YearOf(date) == _year;
    }
}
