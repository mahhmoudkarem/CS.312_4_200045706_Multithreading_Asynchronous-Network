using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.WinForms.Forms;

public class AddEditScheduleForm : BaseForm
{
    private readonly int? _id;
    private readonly ComboBox _course = Ui.Combo();
    private readonly ComboBox _day = Ui.Combo();
    private readonly DateTimePicker _start = NewTimePicker();
    private readonly DateTimePicker _end = NewTimePicker();
    private readonly TextBox _room = Ui.Txt(30);
    private readonly TextBox _instructor = Ui.Txt(100);
    private readonly Button _save = Ui.Btn("Save", ButtonKind.Primary, 120, 40);
    private readonly Button _cancel = Ui.Btn("Cancel", ButtonKind.Ghost, 110, 40);
    private readonly Dictionary<string, Control> _fields = new();
    private bool _loading = true;

    public AddEditScheduleForm(int? id = null)
    {
        _id = id;
        Text = id == null ? "Add Schedule" : "Edit Schedule";
        ClientSize = new Size(560, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        foreach (var day in AcademicRules.WeekDays)
            _day.Items.Add(day);
        _day.SelectedIndex = 0;
        _start.Value = DateTime.Today.AddHours(9);
        _end.Value = DateTime.Today.AddHours(10).AddMinutes(30);

        _fields["CourseId"] = _course;
        _fields["Day"] = _day;
        _fields["StartTime"] = _start;
        _fields["EndTime"] = _end;
        _fields["Room"] = _room;
        _fields["InstructorName"] = _instructor;

        var title = Ui.Lbl(Text, true, 16F);
        title.Location = new Point(20, 14);

        var table = new TableLayoutPanel { Location = new Point(8, 52), Size = new Size(544, 380), ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var courseField = Ui.Field("Course", _course);
        table.Controls.Add(courseField, 0, 0);
        table.SetColumnSpan(courseField, 2);
        table.Controls.Add(Ui.Field("Day", _day), 0, 1);
        table.Controls.Add(Ui.Field("Room", _room), 1, 1);
        table.Controls.Add(Ui.Field("Start Time", _start), 0, 2);
        table.Controls.Add(Ui.Field("End Time", _end), 1, 2);
        var instructorField = Ui.Field("Instructor", _instructor);
        table.Controls.Add(instructorField, 0, 3);
        table.SetColumnSpan(instructorField, 2);

        _save.Location = new Point(300, 450);
        _cancel.Location = new Point(430, 450);
        _cancel.DialogResult = DialogResult.Cancel;
        CancelButton = _cancel;

        Controls.AddRange(new Control[] { title, table, _save, _cancel });

        // Pre-fill the instructor from the course when the admin picks a course.
        _course.SelectionChangeCommitted += (_, _) =>
        {
            if (_course.SelectedItem is LookupItem item && string.IsNullOrWhiteSpace(_instructor.Text))
                _instructor.Text = item.Extra;
        };

        _save.Click += async (_, _) => await SafeAsync(SaveAsync);
        Load += async (_, _) => await SafeAsync(LoadDataAsync);
    }

    private static DateTimePicker NewTimePicker()
    {
        return new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Font = Theme.Regular
        };
    }

    private async Task LoadDataAsync()
    {
        var courses = await App.CallAsync<ICourseService, IReadOnlyList<LookupItem>>(s => s.GetLookupAsync());
        Ui.FillLookup(_course, courses);

        if (_id != null)
        {
            var existing = await App.CallAsync<IScheduleService, ScheduleInput?>(s => s.GetForEditAsync(_id.Value));
            if (existing == null)
            {
                ShowError("This schedule no longer exists.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _course.SelectedValue = existing.CourseId;
            _day.SelectedItem = existing.Day;
            _start.Value = DateTime.Today.Add(existing.StartTime);
            _end.Value = DateTime.Today.Add(existing.EndTime);
            _room.Text = existing.Room;
            _instructor.Text = existing.InstructorName;
        }
        else if (_course.SelectedItem is LookupItem first)
        {
            _instructor.Text = first.Extra;
        }

        _loading = false;
    }

    private async Task SaveAsync()
    {
        if (_loading)
            return;

        var input = new ScheduleInput
        {
            CourseId = Ui.SelectedId(_course) ?? 0,
            Day = _day.SelectedItem is DayOfWeek day ? day : DayOfWeek.Saturday,
            StartTime = _start.Value.TimeOfDay,
            EndTime = _end.Value.TimeOfDay,
            Room = _room.Text,
            InstructorName = _instructor.Text
        };

        var pre = ScheduleValidator.Validate(input);
        if (!ApplyResult(pre, _fields))
            return;

        _save.Enabled = false;
        try
        {
            OperationResult result;
            if (_id == null)
            {
                result = await App.CallAsync<IScheduleService, OperationResult>(s => s.CreateAsync(input));
            }
            else
            {
                var id = _id.Value;
                result = await App.CallAsync<IScheduleService, OperationResult>(s => s.UpdateAsync(id, input));
            }

            if (!ApplyResult(result, _fields))
                return;

            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _save.Enabled = true;
        }
    }
}
