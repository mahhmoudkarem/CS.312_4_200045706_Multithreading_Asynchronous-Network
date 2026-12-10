namespace StudentManagementSystem.WinForms.Forms;

public class CoursesForm : BasePageForm
{
    private readonly TextBox _search = Ui.Txt(100);
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _semester = Ui.Combo();
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly Label _count = Ui.Lbl(string.Empty, false, 9.5F, Theme.Muted);
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private bool _initializing = true;

    public CoursesForm()
    {
        var title = Ui.Lbl("Courses", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var add = Ui.Btn("+ Add Course", ButtonKind.Primary, 130);
        var edit = Ui.Btn("Edit", ButtonKind.Secondary, 80);
        var delete = Ui.Btn("Delete", ButtonKind.Danger, 90);

        var filters = Ui.Toolbar(
            Ui.Field("Search (name or code)", _search, 240),
            Ui.Field("Department", _department, 200),
            Ui.Field("Academic Year", _year, 130),
            Ui.Field("Semester", _semester, 140));
        var actions = Ui.Toolbar(add, edit, delete, _count);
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

        add.Click += async (_, _) => await SafeAsync(AddAsync);
        edit.Click += async (_, _) => await SafeAsync(EditAsync);
        delete.Click += async (_, _) => await SafeAsync(DeleteAsync);
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
                await SafeAsync(EditAsync);
        };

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
        Ui.FillLookup(_department, departments, "All Departments");
        Ui.FillYears(_year, true);
        Ui.FillEnum<Semester>(_semester, "All Semesters");
        _initializing = false;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var filter = new CourseFilter
        {
            Text = _search.Text,
            DepartmentId = Ui.SelectedId(_department),
            AcademicYear = Ui.SelectedYear(_year),
            Semester = Ui.SelectedEnum<Semester>(_semester)
        };

        var courses = await App.CallAsync<ICourseService, IReadOnlyList<CourseDto>>(s => s.SearchAsync(filter));
        Ui.Bind(_grid, courses);
        _count.Text = courses.Count + " course(s)";
    }

    private async Task AddAsync()
    {
        using var form = new AddEditCourseForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task EditAsync()
    {
        var item = Ui.Selected<CourseDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select a course first.");
            return;
        }
        using var form = new AddEditCourseForm(item.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        var item = Ui.Selected<CourseDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select a course first.");
            return;
        }

        if (!Confirm($"Delete the course {item.CourseCode} - {item.CourseName}?\nIts schedules will be deleted too.", "Delete course"))
            return;

        var result = await App.CallAsync<ICourseService, OperationResult>(s => s.DeleteAsync(item.Id));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }
        await LoadAsync();
    }
}
