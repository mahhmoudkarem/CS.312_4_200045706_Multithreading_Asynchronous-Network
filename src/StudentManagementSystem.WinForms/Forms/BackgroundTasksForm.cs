using System.Globalization;
using System.Text;

namespace StudentManagementSystem.WinForms.Forms;

/// <summary>
/// Multithreading / asynchronous programming module of the project. Every long operation runs on a background
/// thread, reports real progress, can be cancelled, and never freezes the window.
/// </summary>
public class BackgroundTasksForm : BasePageForm
{
    // ------------------------------------------------------------------ shared state protected by locks

    /// <summary>Results of an import. Written by the worker thread, read by the UI thread -> protected with a lock.</summary>
    private sealed class ImportStats
    {
        private readonly object _lock = new();
        private int _success;
        private readonly List<string> _failures = new();

        public void AddSuccess() { lock (_lock) { _success++; } }
        public void AddFailure(string text) { lock (_lock) { _failures.Add(text); } }

        public (int Success, int Failed, string[] Failures) Snapshot()
        {
            lock (_lock)
            {
                return (_success, _failures.Count, _failures.ToArray());
            }
        }
    }

    /// <summary>Counters updated by several tasks at the same time (parallel report generation).</summary>
    private sealed class ReportRunStats
    {
        private readonly object _lock = new();
        private int _files;
        private readonly List<string> _failures = new();

        public void AddFiles(int count) { lock (_lock) { _files += count; } }
        public void AddFailure(string text) { lock (_lock) { _failures.Add(text); } }

        public (int Files, int Failed) Snapshot()
        {
            lock (_lock)
            {
                return (_files, _failures.Count);
            }
        }
    }

    // ------------------------------------------------------------------ controls

    private readonly OperationPanel _import = new(
        "1. Import students from CSV",
        "Reads a CSV file and registers every student in the database (one transaction per student).");
    private readonly TextBox _importPath = Ui.Txt(260);

    private readonly OperationPanel _export = new(
        "2. Export all students to CSV",
        "Reads every student from the database and writes them to a CSV file.");

    private readonly OperationPanel _reports = new(
        "3. Generate all reports (PDF + Excel)",
        "Creates the 9 general reports and one academic report per student, 3 files at a time in parallel.");

    private readonly CardPanel _monitorCard = new() { Margin = new Padding(6) };
    private readonly Label _monitorState = Ui.Lbl("Ready", true, 10.5F, Theme.Muted);
    private readonly Label _monitorInfo = Ui.Lbl("Press Start to watch the database statistics.", false, 10F, Theme.Muted);
    private readonly Label _monitorNumbers = Ui.Lbl("-", true, 11F, Theme.Primary);
    private readonly Button _monitorStart = Ui.Btn("Start", ButtonKind.Primary, 110, 34);
    private readonly Button _monitorStop = Ui.Btn("Stop", ButtonKind.Danger, 110, 34);

    private Thread? _monitorThread;
    private CancellationTokenSource? _monitorCts;
    private int _monitorUpdates;

    public BackgroundTasksForm()
    {
        var title = Ui.Lbl("Background Tasks", true, 20F);
        title.Margin = new Padding(0, 0, 0, 4);
        var hint = Ui.Lbl("Long operations run on background threads: the window stays responsive, you can start / cancel them and keep working.",
            false, 10F, Theme.Muted);
        hint.Margin = new Padding(0, 0, 0, 8);

        BuildImportOptions();
        BuildExportOptions();
        BuildReportOptions();
        BuildMonitorCard();

        var grid = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, Tag = "fill", BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        foreach (var panel in new Control[] { _import, _export, _reports, _monitorCard })
            panel.Dock = DockStyle.Fill;
        grid.Controls.Add(_import, 0, 0);
        grid.Controls.Add(_export, 1, 0);
        grid.Controls.Add(_reports, 0, 1);
        grid.Controls.Add(_monitorCard, 1, 1);

        Controls.Add(Ui.Page(title, hint, grid));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _monitorCts?.Cancel(); // the monitor thread ends by itself; no work is left running after the page is closed
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------------ 1) import

    private void BuildImportOptions()
    {
        var browse = Ui.Btn("Browse...", ButtonKind.Ghost, 100, 28);
        _importPath.PlaceholderText = "students.csv";
        _importPath.Width = 230;
        _import.Options.Controls.Add(_importPath);
        _import.Options.Controls.Add(browse);

        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*", Title = "Select the students CSV file" };
            if (dialog.ShowDialog(this) == DialogResult.OK)
                _importPath.Text = dialog.FileName;
        };

        _import.OnStart = async () =>
        {
            var path = _importPath.Text.Trim();
            if (path.Length == 0 || !File.Exists(path))
            {
                ShowError("Choose an existing CSV file first (see Database/sample_students_import.csv).");
                return;
            }
            await _import.RunAsync((progress, ct) => ImportStudentsAsync(path, progress, ct));
        };
    }

    private static async Task<string> ImportStudentsAsync(string path, IProgress<OperationProgress> progress, CancellationToken ct)
    {
        var lines = await File.ReadAllLinesAsync(path, ct);
        if (lines.Length == 0 || !lines[0].TrimStart('\uFEFF').StartsWith("FullName", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The first line must be the header: FullName,NationalId,DateOfBirth,Gender,PhoneNumber,Email,Address,Department,AcademicYear,Password");

        var rows = lines.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        if (rows.Count == 0)
            throw new InvalidDataException("The file contains no student rows.");

        var departments = await LoadDepartmentsAsync(ct);
        var stats = new ImportStats();

        for (var i = 0; i < rows.Count; i++)
        {
            ct.ThrowIfCancellationRequested(); // cooperative cancellation between two students

            var rowNumber = i + 2;
            var input = ParseRow(CsvLine.Split(rows[i]), departments, out var parseError);
            string message;

            if (input == null)
            {
                stats.AddFailure($"Row {rowNumber}: {parseError}");
                message = $"Row {rowNumber} skipped: {parseError}";
            }
            else
            {
                // Each student is saved in its own database transaction (Users + Students).
                var result = await App.CallAsync<IStudentService, OperationResult<string>>(s => s.CreateAsync(input));
                if (result.Succeeded)
                {
                    stats.AddSuccess();
                    message = $"Row {rowNumber}: {input.FullName} registered as {result.Value}";
                }
                else
                {
                    var error = result.AllMessages.Replace(Environment.NewLine, " ");
                    stats.AddFailure($"Row {rowNumber}: {error}");
                    message = $"Row {rowNumber} failed: {error}";
                }
            }

            progress.Report(new OperationProgress((i + 1) * 100 / rows.Count, message));
        }

        var snapshot = stats.Snapshot();
        return $"{snapshot.Success} imported, {snapshot.Failed} failed";
    }

    private sealed record DepartmentInfo(int FacultyId, int DepartmentId, string Name, string Code);

    private static async Task<List<DepartmentInfo>> LoadDepartmentsAsync(CancellationToken ct)
    {
        var result = new List<DepartmentInfo>();
        var faculties = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetFacultiesAsync(ct));

        foreach (var faculty in faculties)
        {
            var facultyId = faculty.Id;
            var lookup = await App.CallAsync<IDepartmentService, IReadOnlyList<LookupItem>>(s => s.GetDepartmentLookupAsync(facultyId, ct));
            var details = await App.CallAsync<IDepartmentService, IReadOnlyList<DepartmentDto>>(s => s.SearchAsync(null, facultyId, ct));

            foreach (var department in lookup)
            {
                var code = details.FirstOrDefault(d => d.Name == department.Name)?.Code ?? string.Empty;
                result.Add(new DepartmentInfo(facultyId, department.Id, department.Name, code));
            }
        }
        return result;
    }

    private static StudentInput? ParseRow(List<string> fields, List<DepartmentInfo> departments, out string? error)
    {
        error = null;
        if (fields.Count < 10)
        {
            error = $"expected 10 columns but found {fields.Count}";
            return null;
        }

        if (!DateTime.TryParseExact(fields[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var birth))
        {
            error = "date of birth must be yyyy-MM-dd";
            return null;
        }

        if (!Enum.TryParse<Gender>(fields[3], true, out var gender))
        {
            error = "gender must be Male or Female";
            return null;
        }

        if (!int.TryParse(fields[8], out var year))
        {
            error = "academic year must be a number";
            return null;
        }

        var department = departments.FirstOrDefault(d =>
            string.Equals(d.Name, fields[7], StringComparison.OrdinalIgnoreCase) ||
            string.Equals(d.Code, fields[7], StringComparison.OrdinalIgnoreCase));
        if (department == null)
        {
            error = $"unknown department '{fields[7]}'";
            return null;
        }

        return new StudentInput
        {
            FullName = fields[0],
            NationalId = fields[1],
            DateOfBirth = birth,
            Gender = gender,
            PhoneNumber = fields[4],
            Email = fields[5],
            Address = fields[6],
            FacultyId = department.FacultyId,
            DepartmentId = department.DepartmentId,
            AcademicYear = year,
            Password = fields[9],
            ConfirmPassword = fields[9]
        };
    }

    // ------------------------------------------------------------------ 2) export

    private void BuildExportOptions()
    {
        _export.OnStart = async () =>
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"students_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                Title = "Export students"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            var path = dialog.FileName;
            await _export.RunAsync((progress, ct) => ExportStudentsAsync(path, progress, ct));
        };
    }

    private static async Task<string> ExportStudentsAsync(string path, IProgress<OperationProgress> progress, CancellationToken ct)
    {
        var students = await App.CallAsync<IStudentService, IReadOnlyList<StudentListDto>>(s => s.SearchAsync(new StudentSearchFilter()));
        if (students.Count == 0)
            return "There are no students to export";

        var completed = false;
        try
        {
            await using (var writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                await writer.WriteLineAsync("StudentId,FullName,Department,AcademicYear,Status,Phone,Email,Registered");

                for (var i = 0; i < students.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    var student = students[i];
                    var line = string.Join(",", new[]
                    {
                        CsvLine.Escape(student.StudentId), CsvLine.Escape(student.FullName), CsvLine.Escape(student.Department),
                        student.AcademicYear.ToString(CultureInfo.InvariantCulture), student.Status.ToString(), CsvLine.Escape(student.Phone),
                        CsvLine.Escape(student.Email), student.RegisteredOn.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                    });
                    await writer.WriteLineAsync(line);

                    progress.Report(new OperationProgress((i + 1) * 100 / students.Count, $"Written {student.StudentId} - {student.FullName}"));
                }

                await writer.FlushAsync(ct);
            }

            completed = true;
            return $"{students.Count} student(s) exported to {Path.GetFileName(path)}";
        }
        finally
        {
            // Resource cleanup: a cancelled or failed export must not leave a half written file behind.
            if (!completed && File.Exists(path))
                File.Delete(path);
        }
    }

    // ------------------------------------------------------------------ 3) reports

    private void BuildReportOptions()
    {
        _reports.OnStart = async () =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Choose the folder where the report files will be created" };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            var folder = dialog.SelectedPath;
            await _reports.RunAsync((progress, ct) => GenerateReportsAsync(folder, progress, ct));
        };
    }

    private static async Task<string> GenerateReportsAsync(string folder, IProgress<OperationProgress> progress, CancellationToken ct)
    {
        var exporter = App.Provider.GetRequiredService<IReportExporter>();
        var output = Path.Combine(folder, "Reports_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(output);

        var students = await App.CallAsync<IStudentService, IReadOnlyList<StudentListDto>>(s => s.SearchAsync(new StudentSearchFilter()));
        var general = new[]
        {
            ReportType.AllStudents, ReportType.StudentsByDepartment, ReportType.StudentsByAcademicYear,
            ReportType.StudentsByStatus, ReportType.Departments, ReportType.Courses, ReportType.CoursesByDepartment,
            ReportType.StudentEnrollment, ReportType.StudentsInEachCourse
        };

        var total = general.Length + students.Count;
        var done = 0;
        var stats = new ReportRunStats();

        // Part 1: the general reports, one after the other.
        foreach (var type in general)
        {
            ct.ThrowIfCancellationRequested();

            var result = await App.CallAsync<IReportService, OperationResult<ReportTable>>(s => s.GenerateAsync(type, new ReportFilter()));
            if (result.Succeeded && result.Value != null)
            {
                await WriteReportAsync(exporter, result.Value, Path.Combine(output, $"{(int)type:00}_{type}"), true, ct);
                stats.AddFiles(2);
            }
            else
            {
                stats.AddFailure($"{type}: {result.AllMessages}");
            }

            var finished = Interlocked.Increment(ref done);
            progress.Report(new OperationProgress(finished * 100 / total, $"Report generated: {type}"));
        }

        // Part 2: one academic report per student, three at the same time. 'done' and the statistics are shared
        // by the parallel tasks: Interlocked and the lock inside ReportRunStats keep them consistent.
        await Parallel.ForEachAsync(students, new ParallelOptions { MaxDegreeOfParallelism = 3, CancellationToken = ct },
            async (student, token) =>
            {
                var filter = new ReportFilter { StudentCode = student.StudentId };
                var result = await App.CallAsync<IReportService, OperationResult<ReportTable>>(s => s.GenerateAsync(ReportType.StudentAcademic, filter));
                if (result.Succeeded && result.Value != null)
                {
                    await WriteReportAsync(exporter, result.Value, Path.Combine(output, $"Academic_{student.StudentId}"), false, token);
                    stats.AddFiles(1);
                }
                else
                {
                    stats.AddFailure($"{student.StudentId}: {result.AllMessages}");
                }

                var finished = Interlocked.Increment(ref done);
                progress.Report(new OperationProgress(finished * 100 / total, $"Academic report: {student.FullName}"));
            });

        var snapshot = stats.Snapshot();
        return $"{snapshot.Files} file(s) created in {output}" + (snapshot.Failed > 0 ? $", {snapshot.Failed} failed" : string.Empty);
    }

    private static async Task WriteReportAsync(IReportExporter exporter, ReportTable table, string pathWithoutExtension, bool includeExcel, CancellationToken ct)
    {
        // PDF / Excel generation is CPU-bound work: it runs on the thread pool with Task.Run.
        var pdf = await Task.Run(() => exporter.ToPdf(table), ct);
        await File.WriteAllBytesAsync(pathWithoutExtension + ".pdf", pdf, ct);

        if (includeExcel)
        {
            var excel = await Task.Run(() => exporter.ToExcel(table), ct);
            await File.WriteAllBytesAsync(pathWithoutExtension + ".xlsx", excel, ct);
        }
    }

    // ------------------------------------------------------------------ 4) live statistics monitor (explicit Thread)

    private void BuildMonitorCard()
    {
        var title = Ui.Lbl("4. Live statistics monitor", true, 12F);
        var description = new Label
        {
            Text = "A dedicated worker Thread reads the statistics from the database every 3 seconds and updates this window with BeginInvoke.",
            AutoSize = false, Height = 38, ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = new Font("Segoe UI", 9F)
        };
        _monitorStop.Enabled = false;

        var layout = Ui.Page(title, description, Ui.Toolbar(_monitorStart, _monitorStop), _monitorState, _monitorNumbers, _monitorInfo);
        layout.Padding = new Padding(0);
        layout.BackColor = Color.Transparent;
        _monitorCard.Controls.Add(layout);

        _monitorStart.Click += (_, _) => StartMonitor();
        _monitorStop.Click += (_, _) => _monitorCts?.Cancel();
    }

    private void StartMonitor()
    {
        if (_monitorThread != null)
            return;

        _monitorCts = new CancellationTokenSource();
        var token = _monitorCts.Token;

        var thread = new Thread(() => MonitorLoop(token))
        {
            IsBackground = true, // never keeps the application alive
            Name = "LiveStatisticsMonitor"
        };
        _monitorThread = thread;

        _monitorStart.Enabled = false;
        _monitorStop.Enabled = true;
        SetMonitorState("Running", Theme.Primary);
        thread.Start();
    }

    /// <summary>Runs on the worker thread - it must never touch a control directly.</summary>
    private void MonitorLoop(CancellationToken token)
    {
        string? failure = null;
        try
        {
            while (!token.IsCancellationRequested)
            {
                // Blocking on this worker thread is fine (it is not the UI thread, so the window cannot freeze).
                var data = App.CallAsync<IDashboardService, AdminDashboardDto>(s => s.GetAdminDashboardAsync(token))
                    .GetAwaiter().GetResult();

                var updates = Interlocked.Increment(ref _monitorUpdates);
                UiThread.Post(this, () => ShowStatistics(data, updates));

                // Cancellable wait: returns immediately when Stop is pressed.
                token.WaitHandle.WaitOne(TimeSpan.FromSeconds(3));
            }
        }
        catch (OperationCanceledException)
        {
            // Stop was pressed while a database call was running: this is a normal end, not an error.
            failure = null;
        }
        catch (Exception ex)
        {
            App.LogException(ex, "Live statistics monitor failed");
            failure = App.FriendlyMessage(ex);
        }
        finally
        {
            UiThread.Post(this, () => OnMonitorEnded(failure));
        }
    }

    private void ShowStatistics(AdminDashboardDto data, int updates)
    {
        _monitorNumbers.Text = $"Students {data.TotalStudents} (active {data.ActiveStudents})  |  Courses {data.TotalCourses}  |  Enrollments {data.TotalEnrollments}";
        _monitorInfo.Text = $"Update #{updates} at {DateTime.Now:HH:mm:ss}  |  Departments: {data.TotalDepartments}";
    }

    private void OnMonitorEnded(string? failure)
    {
        _monitorThread = null;
        _monitorCts?.Dispose();
        _monitorCts = null;
        _monitorStart.Enabled = true;
        _monitorStop.Enabled = false;

        if (failure != null)
            SetMonitorState("Failed: " + failure, Theme.Error);
        else
            SetMonitorState("Stopped", Theme.Warning);
    }

    private void SetMonitorState(string text, Color color)
    {
        _monitorState.Text = text;
        _monitorState.ForeColor = color;
    }
}
