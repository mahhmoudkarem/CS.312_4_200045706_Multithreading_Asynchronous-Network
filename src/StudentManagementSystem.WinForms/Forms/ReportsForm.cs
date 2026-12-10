using System.Data;
using System.Diagnostics;

namespace StudentManagementSystem.WinForms.Forms;

public class ReportsForm : BasePageForm
{
    private sealed class ReportOption
    {
        public ReportOption(ReportType type, string name)
        {
            Type = type;
            Name = name;
        }

        public ReportType Type { get; }
        public string Name { get; }
        public override string ToString() => Name;
    }

    private readonly ComboBox _type = Ui.Combo();
    private readonly DateTimePicker _from = NewDatePicker();
    private readonly DateTimePicker _to = NewDatePicker();
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _semester = Ui.Combo();
    private readonly TextBox _studentCode = Ui.Txt(20);
    private readonly TextBox _search = Ui.Txt(100);
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly Label _count = Ui.Lbl("Choose a report and press Generate.", false, 9.5F, Theme.Muted);
    private readonly Dictionary<string, Control> _fields = new();
    private readonly BindingSource _binding = new();
    private ReportTable? _current;

    public ReportsForm()
    {
        var title = Ui.Lbl("Reports", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        _type.Items.AddRange(new object[]
        {
            new ReportOption(ReportType.AllStudents, "1. All Students"),
            new ReportOption(ReportType.StudentsByDepartment, "2. Students by Department"),
            new ReportOption(ReportType.StudentsByAcademicYear, "3. Students by Academic Year"),
            new ReportOption(ReportType.StudentsByStatus, "4. Students by Status"),
            new ReportOption(ReportType.Departments, "5. Departments"),
            new ReportOption(ReportType.Courses, "6. Courses"),
            new ReportOption(ReportType.CoursesByDepartment, "7. Courses by Department"),
            new ReportOption(ReportType.StudentEnrollment, "8. Student Enrollment"),
            new ReportOption(ReportType.StudentsInEachCourse, "9. Students Enrolled in Each Course"),
            new ReportOption(ReportType.StudentAcademic, "10. Student Academic Report"),
            new ReportOption(ReportType.StudentTimetable, "11. Student Timetable")
        });
        _type.SelectedIndex = 0;
        _type.DropDownWidth = 330;
        Ui.FillYears(_year, true);
        Ui.FillEnum<Semester>(_semester, "All Semesters");
        Ui.DigitsOnly(_studentCode);

        _fields["DateFrom"] = _from;
        _fields["StudentCode"] = _studentCode;

        var filters = Ui.Toolbar(
            Ui.Field("Report", _type, 280),
            Ui.Field("From date", _from, 140),
            Ui.Field("To date", _to, 140),
            Ui.Field("Department", _department, 180),
            Ui.Field("Year", _year, 110),
            Ui.Field("Semester", _semester, 130),
            Ui.Field("Student ID (reports 10-11)", _studentCode, 190));

        var generate = Ui.Btn("Generate", ButtonKind.Primary, 120);
        var print = Ui.Btn("Print", ButtonKind.Secondary, 90);
        var pdf = Ui.Btn("Export PDF", ButtonKind.Ghost, 120);
        var excel = Ui.Btn("Export Excel", ButtonKind.Ghost, 130);
        var searchField = Ui.Field("Search within report", _search, 260);
        var actions = Ui.Toolbar(generate, print, pdf, excel, searchField, _count);
        _count.Margin = new Padding(12, 18, 0, 0);

        Controls.Add(Ui.Page(title, filters, actions, _grid));

        _type.SelectedIndexChanged += (_, _) => UpdateStudentFieldState();
        _search.TextChanged += (_, _) => ShowTable();
        generate.Click += async (_, _) => await SafeAsync(GenerateAsync);
        print.Click += (_, _) => PrintReport();
        pdf.Click += async (_, _) => await SafeAsync(() => ExportAsync(true));
        excel.Click += async (_, _) => await SafeAsync(() => ExportAsync(false));

        UpdateStudentFieldState();
        Load += async (_, _) => await SafeAsync(InitializeAsync);
    }

    private static DateTimePicker NewDatePicker()
    {
        return new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Checked = false,
            Font = Theme.Regular
        };
    }

    private void UpdateStudentFieldState()
    {
        var needsStudent = _type.SelectedItem is ReportOption option
                           && (option.Type == ReportType.StudentAcademic || option.Type == ReportType.StudentTimetable);
        _studentCode.Enabled = needsStudent;
        if (!needsStudent)
            _studentCode.Clear();
    }

    private async Task InitializeAsync()
    {
        var departments = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetDepartmentLookupAsync(null));
        Ui.FillLookup(_department, departments, "All Departments");
    }

    private async Task GenerateAsync()
    {
        if (_type.SelectedItem is not ReportOption option)
            return;

        var filter = new ReportFilter
        {
            DateFrom = _from.Checked ? _from.Value.Date : null,
            DateTo = _to.Checked ? _to.Value.Date : null,
            DepartmentId = Ui.SelectedId(_department),
            AcademicYear = Ui.SelectedYear(_year),
            Semester = Ui.SelectedEnum<Semester>(_semester),
            StudentCode = _studentCode.Text
        };

        var type = option.Type;
        var result = await App.CallAsync<IReportService, OperationResult<ReportTable>>(s => s.GenerateAsync(type, filter));
        if (!ApplyResult(result, _fields))
            return;

        _current = result.Value;
        ShowTable();
    }

    /// <summary>Applies the "search within report" text to the generated report.</summary>
    private ReportTable? FilteredTable()
    {
        if (_current == null)
            return null;

        var text = _search.Text.Trim();
        if (text.Length == 0)
            return _current;

        return new ReportTable
        {
            Title = _current.Title,
            Subtitle = _current.Subtitle + $"  |  Filter: \"{text}\"",
            Columns = _current.Columns,
            Rows = _current.Rows
                .Where(row => row.Any(cell => cell != null && cell.Contains(text, StringComparison.OrdinalIgnoreCase)))
                .ToList()
        };
    }

    private void ShowTable()
    {
        var table = FilteredTable();
        if (table == null)
            return;

        var data = new DataTable();
        foreach (var column in table.Columns)
            data.Columns.Add(column);
        foreach (var row in table.Rows)
            data.Rows.Add(row.Cast<object>().ToArray());

        _binding.DataSource = data;
        _grid.DataSource = _binding;
        _count.Text = $"{table.Title}  -  {table.Rows.Count} row(s)";
    }

    private void PrintReport()
    {
        var table = FilteredTable();
        if (table == null)
        {
            ShowInfo("Generate a report first.");
            return;
        }
        ReportPrinter.Print(this, table);
    }

    private async Task ExportAsync(bool pdf)
    {
        var table = FilteredTable();
        if (table == null)
        {
            ShowInfo("Generate a report first.");
            return;
        }

        var safeName = string.Concat(table.Title.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
        using var dialog = new SaveFileDialog
        {
            Title = pdf ? "Export to PDF" : "Export to Excel",
            Filter = pdf ? "PDF file (*.pdf)|*.pdf" : "Excel workbook (*.xlsx)|*.xlsx",
            FileName = safeName + (pdf ? ".pdf" : ".xlsx"),
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var exporter = App.Provider.GetRequiredService<IReportExporter>();
        var bytes = await Task.Run(() => pdf ? exporter.ToPdf(table) : exporter.ToExcel(table));
        await File.WriteAllBytesAsync(dialog.FileName, bytes);

        if (Confirm("The file was saved:\n" + dialog.FileName + "\n\nOpen it now?", "Export complete"))
            Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
    }
}
