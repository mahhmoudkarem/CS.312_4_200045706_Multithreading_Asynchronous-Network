namespace StudentManagementSystem.WinForms.Controls;

public enum OperationState
{
    Ready,
    Processing,
    Completed,
    Cancelled,
    Failed
}

/// <summary>A progress report sent from a background task to the GUI.</summary>
public sealed class OperationProgress
{
    public OperationProgress(int percent, string message)
    {
        Percent = Math.Clamp(percent, 0, 100);
        Message = message;
    }

    public int Percent { get; }
    public string Message { get; }
}

/// <summary>
/// A card that runs one long operation on a background thread (Task.Run) and shows its state, a progress bar,
/// a percentage and a log. The operation can be cancelled (CancellationTokenSource) and started again.
/// </summary>
public class OperationPanel : CardPanel
{
    private readonly Label _stateLabel = Ui.Lbl("Ready", true, 10.5F, Theme.Muted);
    private readonly Label _percentLabel = Ui.Lbl("0%", false, 10F, Theme.Muted);
    private readonly ProgressBar _bar = new() { Minimum = 0, Maximum = 100, Style = ProgressBarStyle.Continuous, Height = 18 };
    private readonly ListBox _log = new() { Font = new Font("Consolas", 9F), IntegralHeight = false, HorizontalScrollbar = true, Tag = "fill" };
    private CancellationTokenSource? _cts;

    public OperationPanel(string title, string description)
    {
        Margin = new Padding(6);

        Options = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        StartButton = Ui.Btn("Start", ButtonKind.Primary, 110, 34);
        CancelButton = Ui.Btn("Cancel", ButtonKind.Danger, 110, 34);
        CancelButton.Enabled = false;

        var titleLabel = Ui.Lbl(title, true, 12F);
        var descriptionLabel = new Label
        {
            Text = description,
            AutoSize = false,
            Height = 38,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 9F)
        };

        var buttons = Ui.Toolbar(StartButton, CancelButton);
        var statusRow = Ui.Toolbar(_stateLabel, _percentLabel);
        _stateLabel.Margin = new Padding(0, 0, 12, 0);

        var layout = Ui.Page(titleLabel, descriptionLabel, Options, buttons, _bar, statusRow, _log);
        layout.Padding = new Padding(0);
        layout.BackColor = Color.Transparent;
        Controls.Add(layout);

        StartButton.Click += async (_, _) =>
        {
            var handler = OnStart;
            if (handler != null && !IsRunning)
                await handler();
        };
        CancelButton.Click += (_, _) => RequestCancel();
    }

    /// <summary>Controls (file pickers, ...) that belong to this operation.</summary>
    public FlowLayoutPanel Options { get; }

    public Button StartButton { get; }

    public Button CancelButton { get; }

    /// <summary>Called when the user presses Start. It must call RunAsync (or show a message and return).</summary>
    public Func<Task>? OnStart { get; set; }

    public bool IsRunning => _cts != null;

    private void RequestCancel()
    {
        var source = _cts;
        if (source == null || source.IsCancellationRequested)
            return;

        CancelButton.Enabled = false;
        SetState(OperationState.Processing, "Cancelling...");
        source.Cancel();
    }

    /// <summary>
    /// Runs the operation on a worker thread. Progress arrives through IProgress&lt;T&gt; (Progress&lt;T&gt; delivers every
    /// report on the UI thread), the token supports cooperative cancellation, and the finally block always
    /// restores the controls so the operation can be started again.
    /// </summary>
    public async Task RunAsync(Func<IProgress<OperationProgress>, CancellationToken, Task<string>> work)
    {
        if (_cts != null)
            return;

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        var progress = new Progress<OperationProgress>(OnProgress); // created on the UI thread -> callbacks run on it

        _log.Items.Clear();
        _bar.Value = 0;
        _percentLabel.Text = "0%";
        SetBusy(true);
        SetState(OperationState.Processing, "Processing...");

        try
        {
            var summary = await Task.Run(() => work(progress, token), token);
            _bar.Value = 100;
            _percentLabel.Text = "100%";
            SetState(OperationState.Completed, summary);
            AddLog("Completed: " + summary);
        }
        catch (OperationCanceledException)
        {
            SetState(OperationState.Cancelled, "Cancelled by the user.");
            AddLog("The operation was cancelled.");
        }
        catch (Exception ex)
        {
            App.LogException(ex, "Background operation failed");
            var message = ex is InvalidDataException or IOException ? ex.Message : App.FriendlyMessage(ex);
            SetState(OperationState.Failed, message);
            AddLog("Failed: " + message);
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            SetBusy(false);
        }
    }

    private void OnProgress(OperationProgress progress)
    {
        _bar.Value = progress.Percent;
        _percentLabel.Text = progress.Percent + "%";
        AddLog(progress.Message);
    }

    /// <summary>Safe to call from any thread (marshals to the UI thread when needed).</summary>
    public void AddLog(string text)
    {
        UiThread.Post(this, () =>
        {
            _log.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
            if (_log.Items.Count > 300)
                _log.Items.RemoveAt(0);
            _log.TopIndex = _log.Items.Count - 1;
        });
    }

    private void SetBusy(bool busy)
    {
        StartButton.Enabled = !busy;
        CancelButton.Enabled = busy;
        Options.Enabled = !busy;
    }

    private void SetState(OperationState state, string message)
    {
        _stateLabel.Text = state + (string.IsNullOrWhiteSpace(message) || state == OperationState.Ready ? string.Empty : ": " + Shorten(message));
        _stateLabel.ForeColor = state switch
        {
            OperationState.Processing => Theme.Primary,
            OperationState.Completed => Theme.Success,
            OperationState.Cancelled => Theme.Warning,
            OperationState.Failed => Theme.Error,
            _ => Theme.Muted
        };
    }

    private static string Shorten(string text) => text.Length <= 70 ? text : text.Substring(0, 67) + "...";

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _cts?.Cancel();
        base.Dispose(disposing);
    }
}
