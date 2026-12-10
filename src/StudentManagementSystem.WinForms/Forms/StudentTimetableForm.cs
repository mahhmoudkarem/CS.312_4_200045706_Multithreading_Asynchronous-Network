namespace StudentManagementSystem.WinForms.Forms;

public class StudentTimetableForm : BasePageForm
{
    private readonly WeeklyTimetableGrid _grid = new();
    private readonly Label _info = Ui.Lbl(string.Empty, false, 10F, Theme.Muted);

    public StudentTimetableForm()
    {
        var title = Ui.Lbl("My Timetable", true, 20F);
        title.Margin = new Padding(0, 0, 0, 6);
        _info.Margin = new Padding(0, 0, 0, 10);

        Controls.Add(Ui.Page(title, _info, _grid));
        Load += async (_, _) => await SafeAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        var studentId = App.CurrentUser.StudentDbId;
        if (studentId == null)
            return;

        var schedules = await App.CallAsync<IScheduleService, IReadOnlyList<ScheduleDto>>(s => s.GetStudentTimetableAsync(studentId.Value));
        _grid.LoadSchedules(schedules);
        _info.Text = schedules.Count == 0
            ? "You have no scheduled classes yet. Enroll in courses and your timetable will appear here."
            : $"{schedules.Count} weekly class(es) from your enrolled courses.";
    }
}
