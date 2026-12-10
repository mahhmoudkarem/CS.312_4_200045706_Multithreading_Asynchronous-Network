using System.Drawing.Drawing2D;

namespace StudentManagementSystem.WinForms.Controls;

/// <summary>Simple horizontal bar chart drawn with GDI+.</summary>
public class BarChartControl : Control
{
    private List<ChartItem> _items = new();

    public string Title { get; set; } = string.Empty;
    public Color BarColor { get; set; } = Theme.Primary;

    public BarChartControl()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.Surface;
        Size = new Size(380, 220);
    }

    public void SetItems(IEnumerable<ChartItem> items)
    {
        _items = items.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using var titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        using var textFont = new Font("Segoe UI", 9F);
        using var titleBrush = new SolidBrush(Theme.TextColor);
        using var mutedBrush = new SolidBrush(Theme.Muted);
        using var barBrush = new SolidBrush(BarColor);
        using var trackBrush = new SolidBrush(Theme.Border);

        g.DrawString(Title, titleFont, titleBrush, 4, 2);

        if (_items.Count == 0)
        {
            g.DrawString("No data yet", textFont, mutedBrush, 4, 40);
            return;
        }

        const int top = 38;
        const int labelWidth = 130;
        const int valueWidth = 36;
        var rowHeight = 28;
        var max = Math.Max(1, _items.Max(i => i.Value));
        var barAreaWidth = Math.Max(10, Width - labelWidth - valueWidth - 12);

        using var labelFormat = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };

        for (var i = 0; i < _items.Count; i++)
        {
            var y = top + i * rowHeight;
            if (y + rowHeight > Height)
                break;

            var item = _items[i];
            g.DrawString(item.Label, textFont, titleBrush, new RectangleF(4, y, labelWidth - 6, rowHeight), labelFormat);

            var track = new Rectangle(labelWidth, y + 7, barAreaWidth, 14);
            using (var trackPath = Ui.RoundedRect(track, 5))
                g.FillPath(trackBrush, trackPath);

            var barWidth = (int)(barAreaWidth * (item.Value / (double)max));
            if (item.Value > 0)
            {
                var bar = new Rectangle(labelWidth, y + 7, Math.Max(10, barWidth), 14);
                using var barPath = Ui.RoundedRect(bar, 5);
                g.FillPath(barBrush, barPath);
            }

            g.DrawString(item.Value.ToString(), textFont, titleBrush, new RectangleF(labelWidth + barAreaWidth + 6, y, valueWidth, rowHeight), labelFormat);
        }
    }
}
