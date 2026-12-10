using System.Data;

namespace StudentManagementSystem.WinForms.Forms;

public class StudentsForm : BasePageForm
{
    private readonly TextBox _search = Ui.Txt(100);
    private readonly ComboBox _department = Ui.Combo();
    private readonly ComboBox _year = Ui.Combo();
    private readonly ComboBox _status = Ui.Combo();
    private readonly DataGridView _grid = Ui.NewGrid();
    private readonly BindingSource _binding = new();
    private readonly Label _count = Ui.Lbl(string.Empty, false, 9.5F, Theme.Muted);
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private bool _initializing = true;
    private int _requestId;

    public StudentsForm()
    {
        var title = Ui.Lbl("Students", true, 20F);
        title.Margin = new Padding(0, 0, 0, 10);

        var add = Ui.Btn("+ Add Student", ButtonKind.Primary, 130);
        var edit = Ui.Btn("Edit", ButtonKind.Secondary, 80);
        var details = Ui.Btn("Details", ButtonKind.Ghost, 90);
        var changeStatus = Ui.Btn("Change Status", ButtonKind.Ghost, 130);
        var delete = Ui.Btn("Delete", ButtonKind.Danger, 90);
        var clear = Ui.Btn("Clear", ButtonKind.Ghost, 80);

        var filters = Ui.Toolbar(
            Ui.Field("Search (name or Student ID)", _search, 260),
            Ui.Field("Department", _department, 190),
            Ui.Field("Academic Year", _year, 130),
            Ui.Field("Status", _status, 140));
        var actions = Ui.Toolbar(add, edit, details, changeStatus, delete, clear, _count);
        _count.Margin = new Padding(12, 10, 0, 0);

        // The grid is bound to a BindingSource whose DataSource is a DataTable filled by a SqlDataAdapter.
        _grid.DataSource = _binding;

        Controls.Add(Ui.Page(title, filters, actions, _grid));

        _debounce.Tick += async (_, _) =>
        {
            _debounce.Stop();
            await SafeAsync(LoadAsync);
        };
        _search.TextChanged += (_, _) => RestartDebounce();
        _department.SelectedIndexChanged += (_, _) => RestartDebounce();
        _year.SelectedIndexChanged += (_, _) => RestartDebounce();
        _status.SelectedIndexChanged += (_, _) => RestartDebounce();

        add.Click += async (_, _) => await SafeAsync(AddAsync);
        edit.Click += async (_, _) => await SafeAsync(EditAsync);
        details.Click += (_, _) => ShowDetails();
        changeStatus.Click += async (_, _) => await SafeAsync(ChangeStatusAsync);
        delete.Click += async (_, _) => await SafeAsync(DeleteAsync);
        clear.Click += (_, _) => ClearFilters();
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                ShowDetails();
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
        Ui.FillEnum<StudentStatus>(_status, "All Statuses");
        _initializing = false;
        await LoadAsync();
    }

    private void ClearFilters()
    {
        _initializing = true;
        _search.Clear();
        _department.SelectedIndex = 0;
        _year.SelectedIndex = 0;
        _status.SelectedIndex = 0;
        _initializing = false;
        RestartDebounce();
    }

    private async Task LoadAsync()
    {
        var filter = new StudentSearchFilter
        {
            Text = _search.Text,
            DepartmentId = Ui.SelectedId(_department),
            AcademicYear = Ui.SelectedYear(_year),
            Status = Ui.SelectedEnum<StudentStatus>(_status)
        };

        var token = ++_requestId;
        var table = await App.CallAsync<IStudentService, DataTable>(s => s.SearchTableAsync(filter));
        if (token != _requestId)
            return; // a newer search is already running

        _binding.DataSource = table;
        if (_grid.Columns.Contains("Id"))
            _grid.Columns["Id"]!.Visible = false;
        _count.Text = table.Rows.Count + " student(s)";
    }

    /// <summary>Builds a small DTO from the selected DataRowView (the grid shows a DataTable).</summary>
    private StudentListDto? Current(bool showMessage = true)
    {
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView row)
        {
            if (showMessage)
                ShowInfo("Please select a student first.");
            return null;
        }

        return new StudentListDto
        {
            Id = Convert.ToInt32(row["Id"]),
            StudentId = Convert.ToString(row["Student ID"]) ?? string.Empty,
            FullName = Convert.ToString(row["Full Name"]) ?? string.Empty,
            Status = Enum.TryParse<StudentStatus>(Convert.ToString(row["Status"]), out var status) ? status : StudentStatus.Active
        };
    }

    private async Task AddAsync()
    {
        using var form = new AddEditStudentForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task EditAsync()
    {
        var item = Current();
        if (item == null)
            return;
        using var form = new AddEditStudentForm(item.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private void ShowDetails()
    {
        var item = Current(showMessage: false);
        if (item == null)
            return;
        using var form = new StudentDetailsForm(item.Id);
        form.ShowDialog(this);
    }

    private async Task ChangeStatusAsync()
    {
        var item = Current();
        if (item == null)
            return;

        var chosen = Dialogs.Choose(this, "Change status", $"New status for {item.FullName}:",
            Enum.GetValues<StudentStatus>().Cast<object>(), item.Status);
        if (chosen is not StudentStatus status)
            return;

        var result = await App.CallAsync<IStudentService, OperationResult>(s => s.ChangeStatusAsync(item.Id, status));
        if (!result.Succeeded)
            ShowError(result.AllMessages);
        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        var item = Current();
        if (item == null)
            return;

        if (!Confirm($"Delete student {item.FullName} ({item.StudentId})?\nThis also removes the student's login account.", "Delete student"))
            return;

        var result = await App.CallAsync<IStudentService, OperationResult>(s => s.DeleteAsync(item.Id));
        if (!result.Succeeded)
        {
            ShowError(result.AllMessages);
            return;
        }
        await LoadAsync();
    }
}
