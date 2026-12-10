using System.Drawing.Drawing2D;

namespace StudentManagementSystem.WinForms.Helpers;

public enum ButtonKind
{
    Primary,
    Secondary,
    Success,
    Danger,
    Ghost
}

public static class Ui
{
    // ------------------------------------------------------------ drawing

    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Round(Control control, int radius)
    {
        void Apply()
        {
            if (control.Width <= 0 || control.Height <= 0)
                return;
            using var path = RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius);
            control.Region = new Region(path);
        }

        control.SizeChanged += (_, _) => Apply();
        Apply();
    }

    // ------------------------------------------------------------ controls

    public static Button Btn(string text, ButtonKind kind = ButtonKind.Primary, int width = 120, int height = 36)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = Theme.Bold,
            Margin = new Padding(0, 0, 8, 0),
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;

        switch (kind)
        {
            case ButtonKind.Primary:
                button.BackColor = Theme.Primary;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = Theme.PrimaryDark;
                break;
            case ButtonKind.Secondary:
                button.BackColor = Theme.Secondary;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = Theme.SecondaryLight;
                break;
            case ButtonKind.Success:
                button.BackColor = Theme.Success;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(Theme.Success, 0.1f);
                break;
            case ButtonKind.Danger:
                button.BackColor = Theme.Error;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(Theme.Error, 0.1f);
                break;
            default:
                button.BackColor = Theme.Surface;
                button.ForeColor = Theme.Secondary;
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor = Theme.Border;
                button.FlatAppearance.MouseOverBackColor = Theme.Selection;
                break;
        }

        Round(button, 8);
        return button;
    }

    public static Label Lbl(string text, bool bold = false, float size = 10F, Color? color = null)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            BackColor = Color.Transparent,
            ForeColor = color ?? Theme.TextColor,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
        };
    }

    public static TextBox Txt(int maxLength = 0, bool password = false)
    {
        var box = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.Regular,
            BackColor = Theme.Surface,
            UseSystemPasswordChar = password
        };
        if (maxLength > 0)
            box.MaxLength = maxLength;
        return box;
    }

    public static ComboBox Combo()
    {
        return new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Regular,
            BackColor = Theme.Surface
        };
    }

    /// <summary>A label stacked above a control; the control stretches to the panel width.</summary>
    public static Panel Field(string label, Control control, int width = 0)
    {
        var panel = new Panel { Margin = new Padding(6), Height = Math.Max(control.Height, 28) + 28 };
        if (width > 0)
            panel.Width = width;
        else
            panel.Dock = DockStyle.Fill;

        var caption = Lbl(label, false, 9F, Theme.Muted);
        caption.Location = new Point(0, 0);

        control.Location = new Point(0, 22);
        control.Width = panel.Width;
        control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        panel.Controls.Add(caption);
        panel.Controls.Add(control);
        return panel;
    }

    public static void DigitsOnly(TextBox box, bool allowPlus = false)
    {
        box.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar))
                return;
            if (char.IsDigit(e.KeyChar))
                return;
            if (allowPlus && e.KeyChar == '+')
                return;
            e.Handled = true;
        };
    }

    /// <summary>Stacks rows vertically; grids / fill controls share the remaining height.</summary>
    public static TableLayoutPanel Page(params Control[] rows)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = rows.Length,
            Padding = new Padding(20),
            BackColor = Theme.Background
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var fillCount = rows.Count(IsFill);
        foreach (var row in rows)
        {
            layout.RowStyles.Add(IsFill(row)
                ? new RowStyle(SizeType.Percent, 100f / Math.Max(1, fillCount))
                : new RowStyle(SizeType.AutoSize));
            row.Dock = DockStyle.Fill;
            layout.Controls.Add(row);
        }
        return layout;
    }

    private static bool IsFill(Control c) => c is DataGridView || (c.Tag as string) == "fill";

    public static FlowLayoutPanel Toolbar(params Control[] items)
    {
        var bar = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.Transparent
        };
        bar.Controls.AddRange(items);
        return bar;
    }

    // ------------------------------------------------------------ grids

    public static void StyleGrid(DataGridView grid)
    {
        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = Theme.Surface;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Secondary;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.Bold;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Secondary;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 40;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 34;
        grid.GridColor = Theme.Border;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.DefaultCellStyle.Font = Theme.Regular;
        grid.DefaultCellStyle.ForeColor = Theme.TextColor;
        grid.DefaultCellStyle.SelectionBackColor = Theme.Selection;
        grid.DefaultCellStyle.SelectionForeColor = Theme.TextColor;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Theme.Background;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Theme.Selection;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Theme.TextColor;
    }

    public static DataGridView NewGrid()
    {
        var grid = new DataGridView();
        StyleGrid(grid);
        return grid;
    }

    public static void Bind<T>(DataGridView grid, IEnumerable<T> items)
    {
        var source = new BindingSource { DataSource = items.ToList() };
        grid.DataSource = source;
        grid.ClearSelection();
        if (grid.Rows.Count > 0)
            grid.CurrentCell = grid.Rows[0].Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
    }

    public static T? Selected<T>(DataGridView grid) where T : class
    {
        return grid.CurrentRow?.DataBoundItem as T;
    }

    // ------------------------------------------------------------ combo helpers

    public static void FillLookup(ComboBox combo, IEnumerable<LookupItem> items, string? allText = null)
    {
        var list = new List<LookupItem>();
        if (allText != null)
            list.Add(new LookupItem(0, allText));
        list.AddRange(items);

        combo.DataSource = null;
        combo.DisplayMember = "Name";
        combo.ValueMember = "Id";
        combo.DataSource = list;
        if (list.Count > 0)
            combo.SelectedIndex = 0;
    }

    public static int? SelectedId(ComboBox combo)
    {
        return combo.SelectedItem is LookupItem item && item.Id > 0 ? item.Id : null;
    }

    public static void FillYears(ComboBox combo, bool includeAll)
    {
        combo.Items.Clear();
        if (includeAll)
            combo.Items.Add("All Years");
        for (var year = AcademicRules.MinAcademicYear; year <= AcademicRules.MaxAcademicYear; year++)
            combo.Items.Add(year);
        combo.SelectedIndex = 0;
    }

    public static int? SelectedYear(ComboBox combo)
    {
        return combo.SelectedItem is int year ? year : null;
    }

    public static void FillEnum<T>(ComboBox combo, string? allText) where T : struct, Enum
    {
        combo.Items.Clear();
        if (allText != null)
            combo.Items.Add(allText);
        foreach (var value in Enum.GetValues<T>())
            combo.Items.Add(value);
        combo.SelectedIndex = 0;
    }

    public static T? SelectedEnum<T>(ComboBox combo) where T : struct, Enum
    {
        return combo.SelectedItem is T value ? value : null;
    }
}
