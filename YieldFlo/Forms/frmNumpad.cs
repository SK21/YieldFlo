using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using YieldFlo.Classes;
using YieldFlo.Language;

namespace YieldFlo.Forms
{
    /// <summary>
    /// Finger-friendly numeric keypad for tablet input.
    /// Usage: using (var f = new frmNumpad(min, max, current)) {
    ///            if (f.ShowDialog() == DialogResult.OK) value = f.ReturnValue; }
    /// </summary>
    public partial class frmNumpad : Form
    {
        private readonly double _min;
        private readonly double _max;
        private readonly int    _decimals;
        private bool  _overwrite = true;
        private bool  _dragging;
        private Point _dragStart;

        public double ReturnValue { get; private set; }

        public frmNumpad(double min, double max, double current, int decimals = 3, string title = "")
        {
            _min      = min;
            _max      = max;
            _decimals = decimals;
            InitializeComponent();
            WireButtons();
            lblTitle.Text    = title;
            lblMinMax.Text   = string.Format(Lang.lgMinMax, min, max);
            tboxDisplay.Text = current.ToString(CultureInfo.InvariantCulture);

            FormPositions.Restore(this);
            this.FormClosed += (s, e) => FormPositions.Save(this);

            // Drag on the display box and the panel background
            foreach (var ctl in new System.Windows.Forms.Control[] { lblTitle, tboxDisplay, pnlContent })
            {
                ctl.MouseDown += (s, e) => { if (((MouseEventArgs)e).Button == MouseButtons.Left) { _dragging = true;  _dragStart = ((MouseEventArgs)e).Location; } };
                ctl.MouseMove += (s, e) => { if (_dragging) { Left += ((MouseEventArgs)e).X - _dragStart.X; Top += ((MouseEventArgs)e).Y - _dragStart.Y; } };
                ctl.MouseUp   += (s, e) => _dragging = false;
            }
        }

        private void WireButtons()
        {
            btn7.Click     += (s, e) => Append("7");
            btn8.Click     += (s, e) => Append("8");
            btn9.Click     += (s, e) => Append("9");
            btnBack.Click  += (s, e) => Backspace();
            btn4.Click     += (s, e) => Append("4");
            btn5.Click     += (s, e) => Append("5");
            btn6.Click     += (s, e) => Append("6");
            btnClear.Click += (s, e) => { tboxDisplay.Text = ""; _overwrite = false; };
            btn1.Click     += (s, e) => Append("1");
            btn2.Click     += (s, e) => Append("2");
            btn3.Click     += (s, e) => Append("3");
            btnNeg.Click   += (s, e) => ToggleNeg();
            btnDot.Click   += (s, e) => AppendDot();
            btn0.Click     += (s, e) => Append("0");
            btnOK.Click    += btnOK_Click;
            btnCancel.Click += (s, e) => DialogResult = DialogResult.Cancel;
        }

        private void Append(string digit)
        {
            if (_overwrite) { tboxDisplay.Text = ""; _overwrite = false; }
            if (tboxDisplay.Text == "0") tboxDisplay.Text = digit;
            else tboxDisplay.Text += digit;
        }

        private void AppendDot()
        {
            if (_overwrite) { tboxDisplay.Text = "0"; _overwrite = false; }
            if (tboxDisplay.Text.Contains(".")) return;
            if (tboxDisplay.Text == "" || tboxDisplay.Text == "-")
                tboxDisplay.Text += "0";
            tboxDisplay.Text += ".";
        }

        private void Backspace()
        {
            _overwrite = false;
            if (tboxDisplay.Text.Length > 0)
                tboxDisplay.Text = tboxDisplay.Text.Substring(0, tboxDisplay.Text.Length - 1);
        }

        private void ToggleNeg()
        {
            if (_min >= 0) return;
            _overwrite = false;
            if (tboxDisplay.Text.StartsWith("-"))
                tboxDisplay.Text = tboxDisplay.Text.Substring(1);
            else
                tboxDisplay.Text = "-" + tboxDisplay.Text;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if      (e.KeyCode >= Keys.D0      && e.KeyCode <= Keys.D9)      Append(((char)('0' + e.KeyCode - Keys.D0)).ToString());
            else if (e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9) Append(((char)('0' + e.KeyCode - Keys.NumPad0)).ToString());
            else if (e.KeyCode == Keys.OemPeriod || e.KeyCode == Keys.Decimal) AppendDot();
            else if (e.KeyCode == Keys.Back)                                  Backspace();
            else if (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract) ToggleNeg();
            else if (e.KeyCode == Keys.Enter)                                 btnOK_Click(null, EventArgs.Empty);
            else if (e.KeyCode == Keys.Escape)                                DialogResult = DialogResult.Cancel;
            e.Handled = true;
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (!double.TryParse(tboxDisplay.Text, NumberStyles.Any,
                                 CultureInfo.InvariantCulture, out double val))
            {
                tboxDisplay.BackColor = System.Drawing.Color.FromArgb(80, 20, 20);
                return;
            }

            if (val < _min || val > _max)
            {
                tboxDisplay.BackColor = System.Drawing.Color.FromArgb(80, 20, 20);
                lblMinMax.ForeColor   = System.Drawing.Color.OrangeRed;
                return;
            }

            ReturnValue  = Math.Round(val, _decimals);
            DialogResult = DialogResult.OK;
        }
    }
}
