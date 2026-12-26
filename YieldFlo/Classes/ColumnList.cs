using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace YieldFlo.Classes
{
    /// <summary>
    /// Draws the rows of a drop-down in lined-up columns. Add the rows with SetRows; an item's
    /// text is still available as one string.
    /// </summary>
    public class ColumnList
    {
        private class Row
        {
            public string[] Cells;
            public override string ToString() => string.Join("  |  ", Cells.Where(c => c != ""));
        }

        private const int Gap = 22, Pad = 4;
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
            | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        private readonly ComboBox _list;
        private int[] _widths = new int[0];

        /// <summary>Wide enough to show every column in full.</summary>
        public int FullWidth => _widths.Sum() + System.Math.Max(0, _widths.Count(w => w > 0) - 1) * Gap + 2 * Pad;

        public ColumnList(ComboBox cbo)
        {
            _list = cbo;
            cbo.DrawMode   = DrawMode.OwnerDrawFixed;
            cbo.ItemHeight = cbo.Font.Height + 4;
            cbo.DrawItem  += Draw;
        }

        /// <summary>Replaces the rows. Every row has the same number of cells.</summary>
        public void SetRows(List<string[]> rows)
        {
            _widths = new int[rows.Count > 0 ? rows[0].Length : 0];
            foreach (var r in rows)
                for (int i = 0; i < _widths.Length; i++)
                    if (r[i] != "")
                        _widths[i] = System.Math.Max(_widths[i],
                            TextRenderer.MeasureText(r[i], _list.Font, new Size(int.MaxValue, 100),
                                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width);

            _list.Items.Clear();
            _list.Items.AddRange(rows.Select(r => (object)new Row { Cells = r }).ToArray());
        }

        private void Draw(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            var row = (Row)_list.Items[e.Index];

            // Too narrow for everything: the widest columns give way, the short ones stay whole.
            var w = (int[])_widths.Clone();
            int over = FullWidth - e.Bounds.Width;
            while (over > 0 && w.Max() > 40)
            {
                w[Array.IndexOf(w, w.Max())]--;
                over--;
            }

            int x = e.Bounds.X + Pad;
            for (int i = 0; i < w.Length; i++)
            {
                if (w[i] == 0) continue;
                TextRenderer.DrawText(e.Graphics, row.Cells[i], e.Font,
                    new Rectangle(x, e.Bounds.Y, w[i], e.Bounds.Height), e.ForeColor, Flags);
                x += w[i] + Gap;
            }
        }
    }
}
