using System.Drawing.Printing;

namespace StudentManagementSystem.WinForms.Helpers;

public static class ReportPrinter
{
    public static void Print(IWin32Window owner, ReportTable table)
    {
        var rowIndex = 0;

        using var document = new PrintDocument { DocumentName = table.Title };
        document.DefaultPageSettings.Landscape = true;
        document.BeginPrint += (_, _) => rowIndex = 0;
        document.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var bounds = e.MarginBounds;

            using var titleFont = new Font("Segoe UI", 14F, FontStyle.Bold);
            using var headerFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            using var bodyFont = new Font("Segoe UI", 9F);
            using var headerBrush = new SolidBrush(Theme.Primary);
            using var linePen = new Pen(Theme.Border);
            using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };

            float y = bounds.Top;
            g.DrawString(table.Title, titleFont, Brushes.Black, bounds.Left, y);
            y += titleFont.GetHeight(g) + 2;
            g.DrawString(table.Subtitle, bodyFont, Brushes.Gray, bounds.Left, y);
            y += bodyFont.GetHeight(g) + 12;

            var columnCount = Math.Max(1, table.Columns.Count);
            var columnWidth = bounds.Width / (float)columnCount;
            var rowHeight = bodyFont.GetHeight(g) + 10;

            for (var c = 0; c < table.Columns.Count; c++)
            {
                var cell = new RectangleF(bounds.Left + c * columnWidth, y, columnWidth, rowHeight);
                g.FillRectangle(headerBrush, cell);
                var textRect = new RectangleF(cell.X + 4, cell.Y, cell.Width - 8, cell.Height);
                g.DrawString(table.Columns[c], headerFont, Brushes.White, textRect, format);
            }
            y += rowHeight;

            while (rowIndex < table.Rows.Count && y + rowHeight <= bounds.Bottom)
            {
                var row = table.Rows[rowIndex];
                for (var c = 0; c < table.Columns.Count; c++)
                {
                    var value = c < row.Length ? row[c] : string.Empty;
                    var textRect = new RectangleF(bounds.Left + c * columnWidth + 4, y, columnWidth - 8, rowHeight);
                    g.DrawString(value, bodyFont, Brushes.Black, textRect, format);
                }
                g.DrawLine(linePen, bounds.Left, y + rowHeight, bounds.Right, y + rowHeight);
                y += rowHeight;
                rowIndex++;
            }

            e.HasMorePages = rowIndex < table.Rows.Count;
        };

        using var preview = new PrintPreviewDialog
        {
            Document = document,
            Width = 1100,
            Height = 750,
            StartPosition = FormStartPosition.CenterParent
        };
        preview.ShowDialog(owner);
    }
}
