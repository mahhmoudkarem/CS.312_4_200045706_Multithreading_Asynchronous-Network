namespace StudentManagementSystem.WinForms.Forms;

public class EnrollmentsForm : BasePageForm
{
    private readonly TextBox _search = Ui.Txt(100);
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _semester = Ui.Combo();
    private readonly ComboBox _course = Ui.Combo();
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly Label _count = Ui.Lbl(string.Empty, false, 9.5F, Theme.Muted);
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private bool _initializing = true;

    public EnrollmentsForm()
    {
        var title = Ui.Lbl("Enrollments", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var enroll = Ui.Btn("+ Enroll Student", ButtonKind.Primary, 150);
        var remove = Ui.Btn("Remove", ButtonKind.Danger, 100);
        var grade = Ui.Btn("Set Grade", ButtonKind.Secondary, 110);

        var filters = Ui.Toolbar(
            Ui.Field("Search (student or course)", _search, 230),
            Ui.Field("Department", _department, 180),
            Ui.Field("Year", _year, 110),
            Ui.Field("Semester", _semester, 130),
            Ui.Field("Course (students enrolled in)", _course, 260));
        var actions = Ui.Toolbar(enroll, grade, remove, _count);
        _count.Margin = new Padding(12, 10, 0, 0);

        Controls.Add(Ui.Page(title, filters, actions, _grid));

        _debounce.Tick += async (_, _) =>
        {
            _debounce.Stop();
            await SafeAsync(LoadAsync);
        };
        _search.TextChanged += (_, _) => RestartDebounce();
        _department.SelectedIndexChanged += (_, _) => RestartDebounce();
        _year.SelectedIndexChanged += (_, _) => RestartDebounce();
        _semester.SelectedIndexChanged += (_, _) => RestartDebounce();
        _course.SelectedIndexChanged += (_, _) => RestartDebounce();

        enroll.Click += async (_, _) => await SafeAsync(EnrollAsync);
        remove.Click += async (_, _) => await SafeAsync(RemoveAsync);
        grade.Click += async (_, _) => await SafeAsync(SetGradeAsync);

        Load += async (_, _) => await SafeAsync(InitializeAsync);
        FormClosed += (_, _) => _debounce.Dispose();
    }

    private void RestartDebounce()
    {
        if (_initializing)
            return;
        _debounce.Stop();
        _debounce.Start();
    }

    private async Task InitializeAsync()
    {
        var departments = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetDepartmentLookupAsync(null));
        var courses = await App.CallAsync<ICourseService, IReadOnlyList<LookupItem>>(s => s.GetLookupAsync());
        Ui.FillLookup(_department, departments, "All Departments");
        Ui.FillLookup(_course, courses, "All Courses");
        Ui.FillYears(_year, true);
        Ui.FillEnum<Semester>(_semester, "All Semesters");
        _initializing = false;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var filter = new EnrollmentFilter
        {
            Text = _search.Text,
            DepartmentId = Ui.SelectedId(_department),
            AcademicYear = Ui.SelectedYear(_year),
            Semester = Ui.SelectedEnum<Semester>(_semester),
            CourseId = Ui.SelectedId(_course)
        };

        var list = await App.CallAsync<IEnrollmentService, IReadOnlyList<EnrollmentDto>>(s => s.SearchAsync(filter));
        Ui.Bind(_grid, list);
        _count.Text = list.Count + " enrollment(s)";
    }

    private async Task EnrollAsync()
    {
        using var form = new CourseEnrollmentForm(null);
        form.ShowDialog(this);
        await LoadAsync();
    }

    private async Task RemoveAsync()
    {
        var item = Ui.Selected<EnrollmentDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select an enrollment first.");
            return;
        }

        if (!Confirm($"Remove {item.StudentName} from {item.CourseCode} - {item.CourseName}?", "Remove enrollment"))
            return;

        var result = await App.CallAsync<IEnrollmentService, OperationResult>(s => s.RemoveAsync(item.Id));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }
        await LoadAsync();
    }

    private async Task SetGradeAsync()
    {
        var item = Ui.Selected<EnrollmentDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select an enrollment first.");
            return;
        }

        var text = Dialogs.Prompt(this, "Set grade", $"Grade (0-100) for {item.StudentName} in {item.CourseCode}.\nLeave empty to clear the grade:",
            item.Grade?.ToString("0.##") ?? string.Empty);
        if (text == null)
            return;

        decimal? grade = null;
        if (!string.IsNullOrWhiteSpace(text))
        {
            if (!decimal.TryParse(text.Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out var parsed))
            {
                ShowError("The grade must be a number between 0 and 100.");
                return;
            }
            grade = parsed;
        }

        var result = await App.CallAsync<IEnrollmentService, OperationResult>(s => s.SetGradeAsync(item.Id, grade));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }
        await LoadAsync();
    }
}
