using System.Diagnostics;
using System.Reflection;
using System.Drawing.Imaging;

namespace Ecm.UiChecks;

internal sealed record UiCheck(string Name, bool Passed);
internal sealed class ScenarioResult
{
    public string Name { get; set; } = "";
    public string Status { get; set; } = "RUNNING";
    public string Error { get; set; } = "";
    public List<UiCheck> Checks { get; } = new();
    public List<string> Actions { get; } = new();
    public List<string> Images { get; } = new();
    public double Seconds { get; set; }
}

internal sealed class UiDriver : IDisposable
{
    private readonly Form _host;
    private readonly NativeDialogs _dialogs;
    private readonly int _delay;
    private Exception? _postedError;
    public ScenarioResult Result { get; set; } = new();
    public string Output { get; }

    public UiDriver(Form host, string output, bool slow)
    {
        _host = host;
        Output = output;
        _delay = slow ? 450 : 120;
        _dialogs = new NativeDialogs(ex => _postedError ??= ex, Log);
    }

    public void ReportUnhandled(Exception error) => _postedError ??= error;

    public void Log(string text)
    {
        Result.Actions.Add($"{DateTime.Now:HH:mm:ss.fff} {text}");
    }
    public void Assert(bool condition, string name)
    {
        Result.Checks.Add(new UiCheck(name, condition));
        Console.WriteLine($"  {(condition ? "PASS" : "FAIL")}: {name}");
        if (!condition) throw new InvalidOperationException(name);
        ThrowPostedError();
    }
    public static T Field<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(target.GetType().Name, name);
        return (T)field.GetValue(target)!;
    }
    public static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }
    public static Button Button(Control form, string text) => Descendants(form).OfType<Button>()
        .FirstOrDefault(b => string.Equals(b.Text.Replace("&", "").Trim(), text, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Button [{text}] not found in {form.GetType().Name}.");
    public static bool HasButton(Control form, string text) => Descendants(form).OfType<Button>()
        .Any(b => b.Visible && string.Equals(b.Text, text, StringComparison.OrdinalIgnoreCase));

    private void Post(Action action)
    {
        _host.BeginInvoke(new Action(() =>
        {
            try { action(); }
            catch (Exception ex) { _postedError ??= ex; }
        }));
    }
    public async Task SetText(object target, string field, string value)
    {
        var input = Field<TextBox>(target, field);
        input.Text = value;
        // Do not write passwords to the report action log.
        Log($"SET {target.GetType().Name}.{field}" + (field.Contains("password", StringComparison.OrdinalIgnoreCase)
            || field.Contains("confirm", StringComparison.OrdinalIgnoreCase) ? " = [hidden]" : $" = {value}"));
        await Settle();
    }
    public async Task Select(ComboBox combo, Func<object, bool> predicate)
    {
        int index = Enumerable.Range(0, combo.Items.Count).FirstOrDefault(i => predicate(combo.Items[i]!), -1);
        if (index < 0) throw new InvalidOperationException("Requested combo-box option was not found.");
        combo.SelectedIndex = index;
        Log("SELECT " + combo.SelectedItem);
        await Settle();
    }
    public Task SelectText(object target, string field, string text) => Select(Field<ComboBox>(target, field),
        item => string.Equals(item.ToString(), text, StringComparison.OrdinalIgnoreCase));
    public Task SelectId(object target, string field, int? id) => Select(Field<ComboBox>(target, field),
        item => Equals(item.GetType().GetProperty("Id")?.GetValue(item), id));
    public async Task Click(Control root, string caption)
    {
        var button = Button(root, caption);
        if (!button.Enabled || !button.Visible)
            throw new InvalidOperationException($"Button [{caption}] is disabled or hidden.");
        Log($"CLICK {root.GetType().Name} [{caption}]");
        Post(() => { button.Focus(); button.PerformClick(); });
        await Settle();
    }
    public async Task<T> Open<T>(Control owner, string caption, Func<T, bool>? predicate = null) where T : Form
    {
        await Click(owner, caption);
        return await Form<T>(predicate);
    }
    public async Task Show(Form form, bool modal = false)
    {
        Log("OPEN " + form.GetType().Name);
        Post(() => { if (modal) form.ShowDialog(); else form.Show(); });
        await Until(() => form.Visible, "Form did not become visible: " + form.GetType().Name);
        await Settle();
    }
    public async Task<T> Form<T>(Func<T, bool>? predicate = null) where T : Form
    {
        T? found = null;
        await Until(() => (found = Application.OpenForms.OfType<T>().LastOrDefault(f =>
            !f.IsDisposed && f.Visible && (predicate is null || predicate(f)))) is not null,
            "Expected form was not opened: " + typeof(T).Name);
        await Settle();
        return found!;
    }
    public async Task Close(Form form)
    {
        Log("CLOSE " + form.GetType().Name);
        Post(form.Close);
        await Gone(form);
    }
    public Task Gone(Form form) => Until(() => form.IsDisposed || !form.Visible,
        "Form remained open: " + form.GetType().Name);
    public async Task Popup(Control owner, string button, string title, string body = "", int response = NativeDialogs.Ok)
    {
        var expected = _dialogs.Expect(title, body, response);
        await Click(owner, button);
        await AwaitDialog(expected);
    }
    public async Task Popups(Control owner, string button, params (string Title, string Body, int Response)[] sequence)
    {
        var pending = sequence.Select(e => _dialogs.Expect(e.Title, e.Body, e.Response)).ToList();
        await Click(owner, button);
        foreach (var task in pending) await AwaitDialog(task);
    }
    private async Task AwaitDialog(Task<string> expected)
    {
        var timeout = Task.Delay(15000);
        if (await Task.WhenAny(expected, timeout) != expected)
            throw new TimeoutException("The expected confirmation/error dialog did not appear.");
        await expected;
        await Settle();
    }
    public async Task Until(Func<bool> condition, string failure, int milliseconds = 15000)
    {
        var clock = Stopwatch.StartNew();
        while (!condition())
        {
            ThrowPostedError();
            if (clock.ElapsedMilliseconds > milliseconds) throw new TimeoutException(failure);
            await Task.Delay(50);
        }
        ThrowPostedError();
    }
    public async Task Settle() { await Task.Delay(_delay); ThrowPostedError(); }
    private void ThrowPostedError()
    {
        if (_postedError is not null) throw new InvalidOperationException("UI event/dialog failure", _postedError);
    }
    public async Task SelectRow(DataGridView grid, Func<object, bool> predicate)
    {
        var row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.DataBoundItem is not null && predicate(r.DataBoundItem))
            ?? throw new InvalidOperationException("Requested table row was not found.");
        grid.ClearSelection();
        grid.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
        row.Selected = true;
        Log("SELECT table row " + row.Index);
        await Settle();
    }
    public static object? Property(object row, string property) => row.GetType().GetProperty(property)?.GetValue(row);
    public static List<object> Rows(DataGridView grid) => grid.Rows.Cast<DataGridViewRow>()
        .Where(r => !r.IsNewRow && r.DataBoundItem is not null).Select(r => r.DataBoundItem!).ToList();
    public void Snapshot(Form form, string name)
    {
        try
        {
            string filename = $"{Result.Name}-{Result.Images.Count + 1:D2}-{name}.png";
            string directory = Path.Combine(Output, "screenshots");
            Directory.CreateDirectory(directory);
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
            bitmap.Save(Path.Combine(directory, filename), ImageFormat.Png);
            Result.Images.Add("screenshots/" + filename);
        }
        catch (Exception ex) { Log("Screenshot unavailable: " + ex.Message); }
    }
    public async Task Cleanup()
    {
        _postedError = null;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            _dialogs.DismissAll();
            var forms = Application.OpenForms.Cast<Form>().Where(f => f != _host).Reverse().ToArray();
            if (forms.Length == 0) return;
            foreach (var form in forms) if (!form.IsDisposed) Post(form.Close);
            await Task.Delay(150);
            _postedError = null;
        }
        if (Application.OpenForms.Cast<Form>().Any(f => f != _host))
            throw new InvalidOperationException("Unable to close test dialogs; suite stopped to avoid cascading results.");
    }
    public void Dispose() => _dialogs.Dispose();
}
