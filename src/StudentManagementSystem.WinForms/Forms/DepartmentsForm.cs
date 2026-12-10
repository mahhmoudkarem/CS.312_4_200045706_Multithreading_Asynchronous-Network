namespace StudentManagementSystem.WinForms.Forms;

public class DepartmentsForm : BasePageForm
{
    private readonly TextBox _search = Ui.Txt(100);
    private readonly ComboBox _faculty = Ui.Combo();
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly DataGridView _studentsGrid = Ui.NewGrid();
    private readonly Label _studentsTitle = Ui.Lbl("Students in the selected department", true, 12F);
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private readonly System.Windows.Forms.Timer _selectionTimer = new() { Interval = 250 };
    private bool _initializing = true;

    public DepartmentsForm()
    {
        var title = Ui.Lbl("Departments", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var add = Ui.Btn("+ Add Department", ButtonKind.Primary, 160);
        var edit = Ui.Btn("Edit", ButtonKind.Secondary, 80);
        var delete = Ui.Btn("Delete", ButtonKind.Danger, 90);

        var filters = Ui.Toolbar(Ui.Field("Search (name or code)", _search, 260), Ui.Field("Faculty", _faculty, 280));
        var actions = Ui.Toolbar(add, edit, delete);
        _studentsTitle.Margin = new Padding(0, 14, 0, 6);

        Controls.Add(Ui.Page(title, filters, actions, _grid, _studentsTitle, _studentsGrid));

        _debounce.Tick += async (_, _) =>
        {
            _debounce.Stop();
            await SafeAsync(LoadAsync);
        };
        _selectionTimer.Tick += async (_, _) =>
        {
            _selectionTimer.Stop();
            await SafeAsync(LoadStudentsAsync);
        };

        _search.TextChanged += (_, _) => RestartDebounce();
        _faculty.SelectedIndexChanged += (_, _) => RestartDebounce();
        _grid.SelectionChanged += (_, _) =>
        {
            _selectionTimer.Stop();
            _selectionTimer.Start();
        };

        add.Click += async (_, _) => await SafeAsync(AddAsync);
        edit.Click += async (_, _) => await SafeAsync(EditAsync);
        delete.Click += async (_, _) => await SafeAsync(DeleteAsync);

        Load += async (_, _) => await SafeAsync(InitializeAsync);
        FormClosed += (_, _) =>
        {
            _debounce.Dispose();
            _selectionTimer.Dispose();
        };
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
        var faculties = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetFacultiesAsync());
        Ui.FillLookup(_faculty, faculties, "All Faculties");
        _initializing = false;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var text = _search.Text;
        var facultyId = Ui.SelectedId(_faculty);
        var list = await App.CallAsync<IDepartmentService, IReadOnlyList<DepartmentDto>>(s => s.SearchAsync(text, facultyId));
        Ui.Bind(_grid, list);
        await LoadStudentsAsync();
    }

    private async Task LoadStudentsAsync()
    {
        var item = Ui.Selected<DepartmentDto>(_grid);
        if (item == null)
        {
            _studentsGrid.DataSource = null;
            _studentsTitle.Text = "Students in the selected department";
            return;
        }

        var students = await App.CallAsync<IDepartmentService, IReadOnlyList<StudentListDto>>(s => s.GetStudentsAsync(item.Id));
        _studentsTitle.Text = $"Students in {item.Name} ({students.Count})";
        Ui.Bind(_studentsGrid, students);
    }

    private async Task AddAsync()
    {
        using var form = new AddEditDepartmentForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task EditAsync()
    {
        var item = Ui.Selected<DepartmentDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select a department first.");
            return;
        }
        using var form = new AddEditDepartmentForm(item.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        var item = Ui.Selected<DepartmentDto>(_grid);
        if (item == null)
        {
            ShowInfo("Please select a department first.");
            return;
        }

        if (!Confirm($"Delete the department '{item.Name}'?", "Delete department"))
            return;

        var result = await App.CallAsync<IDepartmentService, OperationResult>(s => s.DeleteAsync(item.Id));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }
        await LoadAsync();
    }
}
