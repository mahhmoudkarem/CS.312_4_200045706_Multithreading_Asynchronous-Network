namespace StudentManagementSystem.WinForms.Helpers;

/// <summary>
/// Thread-safe access to Windows Forms controls. Controls may only be touched by the UI thread, so code that
/// runs on a worker thread (background Task, network receive loop, Thread) must go through these helpers.
/// </summary>
public static class UiThread
{
    /// <summary>
    /// Runs the action on the UI thread WITHOUT blocking the caller (BeginInvoke).
    /// Returns false when the control is already closed and the action could not be delivered.
    /// </summary>
    public static bool Post(Control control, Action action)
    {
        if (control.IsDisposed || !control.IsHandleCreated)
            return false;

        try
        {
            if (control.InvokeRequired)
                control.BeginInvoke(action);
            else
                action();
            return true;
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            // The window was closed between the check and the call: nothing left to update.
            return false;
        }
    }

    /// <summary>Runs the function on the UI thread and waits for its result (Invoke).</summary>
    public static T Send<T>(Control control, Func<T> function)
    {
        if (control.InvokeRequired)
            return (T)control.Invoke(function)!;
        return function();
    }
}
