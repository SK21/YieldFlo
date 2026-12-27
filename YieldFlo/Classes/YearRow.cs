using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace YieldFlo.Classes
{
    /// <summary>
    /// A year list in a row of its own at the top of a form's panel, there only when the jobs
    /// have more than one year. Everything else on the panel moves down for it.
    /// </summary>
    public class YearRow
    {
        private const int RowHeight = 40;
        private readonly Form _form;
        private readonly Control _panel;
        private readonly ComboBox _cbo = new ComboBox();
        private readonly YearFilter _years = new YearFilter(shared: true);
        private bool _filling;

        public YearRow(Form form, Control panel, Font font, Action changed)
        {
            _form  = form;
            _panel = panel;
            _cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbo.Font      = font;
            _cbo.BackColor = Color.FromArgb(60, 60, 60);
            _cbo.ForeColor = Color.White;
            _cbo.Bounds    = new Rectangle(4, 4, 200, 32);
            _cbo.Visible   = false;
            _cbo.SelectedIndexChanged += (s, e) =>
            {
                if (!_filling) _years.Take(_cbo);
            };
            void Reload() { if (form.IsHandleCreated && !form.IsDisposed) form.BeginInvoke(changed); }
            YearFilter.Changed += Reload;
            form.Disposed += (s, e) => YearFilter.Changed -= Reload;
            panel.Controls.Add(_cbo);
        }

        public bool Shows(string date) => _years.Shows(date);

        /// <summary>See YearFilter.Fill. showDate is shown whatever year was chosen.</summary>
        public void Fill(List<string> dates, string activeDate, string showDate = null)
        {
            _filling = true;
            if (showDate != null) _years.Show(showDate);
            _years.Fill(_cbo, dates, activeDate);
            _filling = false;

            if (_years.HasChoice == _shown) return;
            _shown = _years.HasChoice;
            int dy = _shown ? RowHeight : -RowHeight;
            _form.MaximumSize = _form.MinimumSize = Size.Empty;
            _form.Height += dy;
            foreach (Control c in _panel.Controls)
                if (c != _cbo) c.Top += dy;
            _cbo.Visible = _shown;
        }
        private bool _shown;
    }
}
