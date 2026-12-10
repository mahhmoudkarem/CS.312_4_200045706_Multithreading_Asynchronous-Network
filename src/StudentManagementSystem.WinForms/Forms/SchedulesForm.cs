namespace StudentManagementSystem.WinForms.Forms;

public class SchedulesForm : BasePageForm
{
    private readonly TextBox _search = Ui.Txt(100);
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _semester = Ui.Combo();
    private readonly ComboBox _day = Ui.Combo();
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly Label _count = Ui.Lbl(string.Empty, false, 9.5F, Theme.Muted);
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private bool _initializing = true;

    public SchedulesForm()
    {
        var title = Ui.Lbl("Schedules & Timetable", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var add = Ui.Btn("+ Add Schedule", ButtonKind.Primary, 140);
        var edit = Ui.Btn("Edit", ButtonKind.Secondary, 80);
        var delete = Ui.Btn("Delete", ButtonKind.Danger, 90);

        var filters = Ui.Toolbar(
            Ui.Field("Search (course, room, instructor)", _search, 270),
            Ui.Field("Department", _department, 190),
            Ui.Field("Year", _year, 110),
            Ui.Field("Semester", _semester, 130),
            Ui.Field("Day", _day, 140));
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
        _day.SelectedIndexChanged += (_, _) => RestartDebounce();

        add.Click += async (_, _) => await SafeAsync(AddAsync);
        edit.Click += async (_, _) => await SafeAsync(EditAsync);
        delete.Click += async (_, _) => await SafeAsync(DeleteAsync);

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

        _day.Items.Clear();
        _day.Items.Add("All Days");
        foreach (var day in AcademicRules.WeekDays)
            _day.Items.Add(day);
        _day.SelectedIndex = 0;

        _initializing = false;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var filter = new ScheduleFilter
        {
            Text = _search.Text,
            DepartmentId = Ui.SelectedId(_department),
            AcademicYear = Ui.SelectedYear(_year),
            Semester = Ui.SelectedEnum<Semester>(_semester),
            Day = Ui.SelectedEnum<DayOfWeek>(_day)
        };

        var list = await App.CallAsync<IScheduleService, IReadOnlyList<ScheduleDto>>(s => s.SearchAsync(filter));
        Ui.Bind(_grid, list);
        _count.Text = list.Count + " class(es)";
    }

    private async Task AddAsync()
    {
        using var form = new AddEditScheduleForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task EditAsync()
    {
        var item = Ui.Selected<ScheduleDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select a schedule first.");
            return;
        }
        using var form = new AddEditScheduleForm(item.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        var item = Ui.Selected<ScheduleDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select a schedule first.");
            return;
        }

        if (!Confirm($"Delete {item.CourseCode} on {item.Day} ({item.Time})?", "Delete schedule"))
            return;

        var result = await App.CallAsync<IScheduleService, OperationResult>(s => s.DeleteAsync(item.Id));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }
        await LoadAsync();
    }
}
