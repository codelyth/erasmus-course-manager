using System.Runtime.InteropServices;
using System.Text;

namespace Ecm.UiChecks;

internal sealed record DialogExpectation(string Title, string Body, int Button,
    TaskCompletionSource<string> Completion);

internal sealed class NativeDialogs : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 60 };
    private readonly Queue<DialogExpectation> _expected = new();
    private readonly Action<Exception> _onError;
    private readonly Action<string> _log;
    private bool _handling;
    public const int Ok = NativeDialogsIds.Ok, Cancel = NativeDialogsIds.Cancel,
        Yes = NativeDialogsIds.Yes, No = NativeDialogsIds.No;

    public NativeDialogs(Action<Exception> onError, Action<string> log)
    {
        _onError = onError;
        _log = log;
        _timer.Tick += (_, _) => Inspect();
        _timer.Start();
    }

    public Task<string> Expect(string title, string body, int button)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        _expected.Enqueue(new DialogExpectation(title, body, button, completion));
        return completion.Task;
    }

    private void Inspect()
    {
        if (_handling) return;
        _handling = true;
        try
        {
            foreach (IntPtr window in FindDialogs())
            {
                string title = Text(window);
                var texts = new List<string>();
                EnumChildWindows(window, (child, _) =>
                {
                    if (Class(child) == "Static" && Text(child).Length > 0) texts.Add(Text(child));
                    return true;
                }, IntPtr.Zero);
                string body = string.Join(" ", texts);
                var expected = _expected.Count > 0 ? _expected.Dequeue() : null;
                bool matches = expected is not null
                    && title.Contains(expected.Title, StringComparison.OrdinalIgnoreCase)
                    && body.Contains(expected.Body, StringComparison.OrdinalIgnoreCase);
                var buttons = FindButtons(window);
                int button = matches ? expected!.Button : SafeDismissButton(window);
                _log($"DIALOG [{title}] {body}");
                _log("DIALOG BUTTONS: " + string.Join("; ", buttons.Select(b => $"ID={b.Id}, Text=[{b.Caption}]")));
                if (!matches)
                {
                    var error = new InvalidOperationException(
                        $"Unexpected dialog [{title}]: {body}. Expected [{expected?.Title}] containing [{expected?.Body}].");
                    _onError(error);
                    expected?.Completion.TrySetException(error);
                }
                DialogButton? selected = matches
                    ? DialogButtonSelector.Resolve(buttons, button)
                    : buttons.FirstOrDefault(b => button != 0 && b.Id == button);
                IntPtr control = selected?.Handle ?? IntPtr.Zero;
                if (control != IntPtr.Zero)
                {
                    if (selected!.Id != button)
                        _log($"Using the single visible button for OK (actual ID {selected.Id}).");
                    if (!PostMessage(control, 0x00F5, IntPtr.Zero, IntPtr.Zero)) // BM_CLICK
                    {
                        var error = new InvalidOperationException($"Could not post a button click to dialog [{title}].");
                        _onError(error);
                        expected?.Completion.TrySetException(error);
                    }
                }
                else
                {
                    var error = new InvalidOperationException($"Dialog [{title}] has no expected button ID {button}.");
                    _onError(error);
                    expected?.Completion.TrySetException(error);
                    PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
                }
                if (matches) expected!.Completion.TrySetResult(body);
            }
        }
        finally { _handling = false; }
    }

    public void DismissAll()
    {
        while (_expected.Count > 0) _expected.Dequeue().Completion.TrySetCanceled();
        foreach (var window in FindDialogs())
        {
            int response = SafeDismissButton(window);
            var selected = FindButtons(window).FirstOrDefault(b => response != 0 && b.Id == response);
            var button = selected?.Handle ?? IntPtr.Zero;
            if (button != IntPtr.Zero) PostMessage(button, 0x00F5, IntPtr.Zero, IntPtr.Zero);
            else PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero);
        }
    }

    private static List<DialogButton> FindButtons(IntPtr window)
    {
        var buttons = new List<DialogButton>();
        EnumChildWindows(window, (child, _) =>
        {
            if (string.Equals(Class(child), "Button", StringComparison.OrdinalIgnoreCase)
                && IsWindowVisible(child) && IsWindowEnabled(child))
                buttons.Add(new DialogButton(child, GetDlgCtrlID(child), Text(child)));
            return true;
        }, IntPtr.Zero);
        return buttons;
    }

    private static int SafeDismissButton(IntPtr window)
    {
        if (GetDlgItem(window, No) != IntPtr.Zero) return No;
        if (GetDlgItem(window, Cancel) != IntPtr.Zero) return Cancel;
        if (GetDlgItem(window, Ok) != IntPtr.Zero) return Ok;
        return 0;
    }

    private static List<IntPtr> FindDialogs()
    {
        var result = new List<IntPtr>();
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out uint pid);
            if (pid == (uint)Environment.ProcessId && IsWindowVisible(window) && Class(window) == "#32770")
                result.Add(window);
            return true;
        }, IntPtr.Zero);
        return result;
    }

    private static string Text(IntPtr window)
    {
        var text = new StringBuilder(8192);
        GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }
    private static string Class(IntPtr window)
    {
        var text = new StringBuilder(256);
        GetClassName(window, text, text.Capacity);
        return text.ToString();
    }
    public void Dispose() { _timer.Stop(); _timer.Dispose(); }
    private delegate bool EnumWindowProc(IntPtr window, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumWindowProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder text, int maxCount);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetDlgCtrlID(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetDlgItem(IntPtr window, int id);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
