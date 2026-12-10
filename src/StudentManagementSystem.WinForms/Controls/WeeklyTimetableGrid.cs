using System.Data;

namespace StudentManagementSystem.WinForms.Controls;

/// <summary>Weekly timetable: one row per time slot, one column per day (Saturday to Friday).</summary>
public class WeeklyTimetableGrid : DataGridView
{
    public WeeklyTimetableGrid()
    {
        Ui.StyleGrid(this);
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        DefaultCellStyle.Alignment = DataGridViewContentAlignment.TopCenter;
        CellBorderStyle = DataGridViewCellBorderStyle.Single;
        AlternatingRowsDefaultCellStyle.BackColor = Theme.Surface;
    }

    public void LoadSchedules(IEnumerable<ScheduleDto> schedules)
    {
        var list = schedules.ToList();
        var slots = list
            .Select(s => new { s.StartTime, s.EndTime })
            .Distinct()
            .OrderBy(s => s.StartTime)
            .ToList();

        var table = new DataTable();
        table.Columns.Add("Time");
        foreach (var day in AcademicRules.WeekDays)
            table.Columns.Add(day.ToString());

        foreach (var slot in slots)
        {
            var row = table.NewRow();
            row["Time"] = Formats.Time(slot.StartTime) + " - " + Formats.Time(slot.EndTime);

            foreach (var day in AcademicRules.WeekDays)
            {
                var items = list
                    .Where(s => s.Day == day && s.StartTime == slot.StartTime && s.EndTime == slot.EndTime)
                    .Select(s => s.CourseCode + Environment.NewLine + s.CourseName + Environment.NewLine + "Room " + s.Room);
                row[day.ToString()] = string.Join(Environment.NewLine + Environment.NewLine, items);
            }
            table.Rows.Add(row);
        }

        DataSource = table;
        foreach (DataGridViewColumn column in Columns)
            column.SortMode = DataGridViewColumnSortMode.NotSortable;

        if (Columns.Count > 0)
        {
            Columns[0].DefaultCellStyle.Font = Theme.Bold;
            Columns[0].DefaultCellStyle.BackColor = Theme.Selection;
            Columns[0].FillWeight = 60;
        }
        ClearSelection();
    }
}
